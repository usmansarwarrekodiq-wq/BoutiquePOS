
/* =========================================================================
   POS DB - 03_procs.sql (v3 - robust compatibility)
   - No inline expressions in EXEC parameter lists
   - Precompute @details strings before EXEC spAudit
   - Avoid scalar subqueries in EXEC params (use vars)
   - Replace CONCAT/FORMAT with + / RIGHT(REPLICATE(...))
   - Fix temp-table usage in spLoyalty_Add
   ========================================================================= */

-- USE POS_DB;
-- GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* ===============================
   Utility: Audit
   =============================== */
IF OBJECT_ID('dbo.spAudit','P') IS NOT NULL DROP PROC dbo.spAudit;
GO
CREATE PROC dbo.spAudit
    @UserId INT = NULL,
    @ShopId INT = NULL,
    @Action NVARCHAR(100),
    @Entity NVARCHAR(60) = NULL,
    @EntityId INT = NULL,
    @Details NVARCHAR(2000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.AuditLog (UserId, ShopId, Action, Entity, EntityId, Details)
    VALUES (@UserId, @ShopId, @Action, @Entity, @EntityId, @Details);
END
GO

/* ===============================
   Utility: Next doc number per shop
   =============================== */
IF OBJECT_ID('dbo.DocSequence','U') IS NULL
BEGIN
    CREATE TABLE dbo.DocSequence (
        ShopId INT NOT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
        Prefix NVARCHAR(10) NOT NULL DEFAULT 'S',
        LastNumber INT NOT NULL DEFAULT 0,
        PRIMARY KEY (ShopId)
    );
END
GO

IF OBJECT_ID('dbo.spNextDocNo','P') IS NOT NULL DROP PROC dbo.spNextDocNo;
GO
CREATE PROC dbo.spNextDocNo
    @ShopId INT,
    @DocNo NVARCHAR(40) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    MERGE dbo.DocSequence AS t
    USING (SELECT @ShopId AS ShopId) AS s
    ON (t.ShopId = s.ShopId)
    WHEN MATCHED THEN
        UPDATE SET LastNumber = t.LastNumber + 1
    WHEN NOT MATCHED THEN
        INSERT (ShopId, LastNumber) VALUES (s.ShopId, 1);

    DECLARE @n INT = (SELECT LastNumber FROM dbo.DocSequence WHERE ShopId=@ShopId);
    DECLARE @prefix NVARCHAR(10) = (SELECT Prefix FROM dbo.DocSequence WHERE ShopId=@ShopId);

    -- Build like S000001
    SET @DocNo = @prefix + RIGHT(REPLICATE('0',6) + CAST(@n AS VARCHAR(12)), 6);
END
GO

/* ===============================
   POS: Create sale header
   =============================== */
IF OBJECT_ID('dbo.spSale_Create','P') IS NOT NULL DROP PROC dbo.spSale_Create;
GO
CREATE PROC dbo.spSale_Create
    @ShopId INT,
    @RegisterId INT = NULL,
    @CashierId INT = NULL,
    @CustomerId INT = NULL,
    @Type NVARCHAR(20) = 'SALE',
    @DocNo NVARCHAR(40) = NULL OUTPUT,
    @SaleId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    IF @DocNo IS NULL
        EXEC dbo.spNextDocNo @ShopId=@ShopId, @DocNo=@DocNo OUTPUT;

    INSERT INTO dbo.Sale (ShopId, RegisterId, CashierId, CustomerId, DocNo, Type, Status)
    VALUES (@ShopId, @RegisterId, @CashierId, @CustomerId, @DocNo, @Type, 'OPEN');

    SET @SaleId = SCOPE_IDENTITY();

    DECLARE @details NVARCHAR(2000);
    SET @details = N'DocNo=' + ISNULL(@DocNo,N'') + N';Type=' + ISNULL(@Type,N'');
    EXEC dbo.spAudit 
        @UserId=@CashierId, 
        @ShopId=@ShopId, 
        @Action=N'SALE_CREATE', 
        @Entity=N'Sale', 
        @EntityId=@SaleId, 
        @Details=@details;
END
GO

/* ===============================
   POS: Add item to sale
   =============================== */
IF OBJECT_ID('dbo.spSale_AddItem','P') IS NOT NULL DROP PROC dbo.spSale_AddItem;
GO
CREATE PROC dbo.spSale_AddItem
    @SaleId INT,
    @VariantId INT,
    @Qty DECIMAL(18,4),
    @UnitPrice DECIMAL(18,4) = NULL,  -- if null, use ProductVariant.BasePrice
    @DiscountPct DECIMAL(9,4) = 0,
    @DiscountAmount DECIMAL(18,4) = 0,
    @TaxRateId INT = NULL,
    @UserId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ShopId INT, @Type NVARCHAR(20);
    SELECT @ShopId = ShopId, @Type=Type FROM dbo.Sale WHERE SaleId=@SaleId;

    IF @UnitPrice IS NULL
        SELECT @UnitPrice = BasePrice FROM dbo.ProductVariant WHERE VariantId=@VariantId;

    DECLARE @taxRate DECIMAL(9,4) = 0;
    IF @TaxRateId IS NOT NULL
        SELECT @taxRate = RatePercent FROM dbo.TaxRate WHERE TaxRateId=@TaxRateId;
    ELSE
        SELECT TOP 1 @TaxRateId = pr.DefaultTaxRateId, @taxRate = ISNULL(tr.RatePercent,0)
        FROM dbo.Product pr
        JOIN dbo.ProductVariant pv ON pv.ProductId = pr.ProductId
        LEFT JOIN dbo.TaxRate tr ON tr.TaxRateId = pr.DefaultTaxRateId
        WHERE pv.VariantId=@VariantId;

    DECLARE @shopTaxInclusive BIT = (SELECT TaxInclusive FROM dbo.Shop WHERE ShopId=@ShopId);

    DECLARE @priceBeforeDiscount DECIMAL(18,4) = @UnitPrice;
    DECLARE @discount DECIMAL(18,4) = 
        CASE 
            WHEN @DiscountPct > 0 THEN ROUND(@priceBeforeDiscount * (@DiscountPct/100.0), 4)
            ELSE @DiscountAmount 
        END;

    DECLARE @priceAfterDiscount DECIMAL(18,4) = @priceBeforeDiscount - ISNULL(@discount,0);
    IF @priceAfterDiscount < 0 SET @priceAfterDiscount = 0;

    DECLARE @taxPerUnit DECIMAL(18,4) =
        CASE WHEN @shopTaxInclusive = 1
             THEN ROUND(@priceAfterDiscount - (@priceAfterDiscount / (1 + (@taxRate/100.0))), 4)
             ELSE ROUND(@priceAfterDiscount * (@taxRate/100.0), 4)
        END;

    DECLARE @lineTotal DECIMAL(18,4) =
        CASE WHEN @shopTaxInclusive = 1
             THEN ROUND(@priceAfterDiscount * @Qty, 4)
             ELSE ROUND((@priceAfterDiscount + @taxPerUnit) * @Qty, 4)
        END;

    INSERT INTO dbo.SaleLine (SaleId, VariantId, Qty, UnitPrice, DiscountPct, DiscountAmount, TaxRateId, TaxAmount, LineTotal)
    VALUES (@SaleId, @VariantId, @Qty, @UnitPrice, @DiscountPct, @DiscountAmount, @TaxRateId, @taxPerUnit * @Qty, @lineTotal);

    -- Reserve stock for positive quantities on SALE or LAYAWAY
    IF @Qty > 0 AND (@Type IN ('SALE','LAYAWAY'))
    BEGIN
        MERGE dbo.Stock AS s
        USING (SELECT (SELECT ShopId FROM dbo.Sale WHERE SaleId=@SaleId) AS ShopId, @VariantId AS VariantId) AS src
        ON s.ShopId = src.ShopId AND s.VariantId = src.VariantId
        WHEN MATCHED THEN UPDATE SET Reserved = s.Reserved + @Qty
        WHEN NOT MATCHED THEN INSERT (ShopId, VariantId, OnHand, Reserved) VALUES (src.ShopId, src.VariantId, 0, @Qty);

        INSERT INTO dbo.StockTxn (ShopId, VariantId, TxnType, QtyDelta, RefTable, RefId, CreatedBy, Notes)
        SELECT ShopId, @VariantId, 'RESERVE', @Qty, 'Sale', @SaleId, ISNULL(@UserId,0), 'Reserve on add item'
        FROM dbo.Sale WHERE SaleId=@SaleId;
    END

    -- Recalculate sale totals
    EXEC dbo.spSale_RecalcTotals @SaleId;

    DECLARE @details NVARCHAR(2000);
    SET @details = N'Variant=' + CAST(@VariantId AS NVARCHAR(20)) + N';Qty=' + CAST(@Qty AS NVARCHAR(50));
    EXEC dbo.spAudit 
        @UserId=@UserId, 
        @ShopId=@ShopId, 
        @Action=N'SALE_ADD_ITEM', 
        @Entity=N'Sale', 
        @EntityId=@SaleId, 
        @Details=@details;
END
GO

/* ===============================
   POS: Recalculate totals
   =============================== */
IF OBJECT_ID('dbo.spSale_RecalcTotals','P') IS NOT NULL DROP PROC dbo.spSale_RecalcTotals;
GO
CREATE PROC dbo.spSale_RecalcTotals
    @SaleId INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @shopTaxInclusive BIT = (SELECT sh.TaxInclusive FROM dbo.Sale sa JOIN dbo.Shop sh ON sa.ShopId=sh.ShopId WHERE sa.SaleId=@SaleId);

    ;WITH x AS (
        SELECT 
            SUM(CASE WHEN @shopTaxInclusive=1 THEN (sl.UnitPrice - ISNULL(NULLIF(sl.DiscountAmount,0),0) - (sl.UnitPrice * (sl.DiscountPct/100.0))) * sl.Qty - sl.TaxAmount
                     ELSE (sl.UnitPrice - ISNULL(NULLIF(sl.DiscountAmount,0),0) - (sl.UnitPrice * (sl.DiscountPct/100.0))) * sl.Qty END) AS Subtotal,
            SUM(sl.DiscountAmount + (sl.UnitPrice * (sl.DiscountPct/100.0)) * sl.Qty) AS DiscTotal,
            SUM(sl.TaxAmount) AS TaxTotal,
            SUM(sl.LineTotal) AS Total
        FROM dbo.SaleLine sl
        WHERE sl.SaleId=@SaleId
    )
    UPDATE sa
    SET Subtotal = ISNULL(x.Subtotal,0),
        DiscountTotal = ISNULL(x.DiscTotal,0),
        TaxTotal = ISNULL(x.TaxTotal,0),
        Total = ISNULL(x.Total,0),
        BalanceDue = ISNULL(x.Total,0) - AmountPaid
    FROM dbo.Sale sa
    CROSS APPLY x
    WHERE sa.SaleId=@SaleId;
END
GO

/* ===============================
   POS: Add payment
   =============================== */
IF OBJECT_ID('dbo.spSale_AddPayment','P') IS NOT NULL DROP PROC dbo.spSale_AddPayment;
GO
CREATE PROC dbo.spSale_AddPayment
    @SaleId INT,
    @PaymentMethodCode NVARCHAR(40),
    @Amount DECIMAL(18,4),
    @ExternalRef NVARCHAR(120) = NULL,
    @GiftCardCode NVARCHAR(40) = NULL,
    @UserId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @PaymentMethodId INT, @IsCash BIT;
    SELECT @PaymentMethodId = PaymentMethodId, @IsCash = IsCash
    FROM dbo.PaymentMethod WHERE Code=@PaymentMethodCode AND IsActive=1;

    IF @PaymentMethodId IS NULL
        THROW 50001, 'Invalid payment method', 1;

    DECLARE @GiftCardId INT = NULL;
    IF @GiftCardCode IS NOT NULL
        SELECT @GiftCardId = GiftCardId FROM dbo.GiftCard WHERE Code=@GiftCardCode AND IsActive=1;

    IF @GiftCardCode IS NOT NULL AND @GiftCardId IS NULL
        THROW 50002, 'Invalid gift card', 1;

    -- Gift card balance check
    IF @GiftCardId IS NOT NULL
    BEGIN
        DECLARE @bal DECIMAL(18,4) = (SELECT Balance FROM dbo.GiftCard WHERE GiftCardId=@GiftCardId);
        IF @bal < @Amount
            THROW 50003, 'Insufficient gift card balance', 1;
        -- Redeem
        UPDATE dbo.GiftCard SET Balance = Balance - @Amount WHERE GiftCardId=@GiftCardId;
        INSERT INTO dbo.GiftCardTxn (GiftCardId, AmountDelta, Reason, RefTable, RefId)
        VALUES (@GiftCardId, -@Amount, 'REDEEM', 'Sale', @SaleId);
    END

    INSERT INTO dbo.SalePayment (SaleId, PaymentMethodId, Amount, ExternalRef, GiftCardId)
    VALUES (@SaleId, @PaymentMethodId, @Amount, @ExternalRef, @GiftCardId);

    -- Update cash drawer for cash payments
    IF @IsCash = 1
    BEGIN
        DECLARE @ShiftId INT = (
            SELECT TOP 1 ShiftId 
            FROM dbo.Shift 
            WHERE Status='OPEN' 
              AND RegisterId=(SELECT RegisterId FROM dbo.Sale WHERE SaleId=@SaleId) 
            ORDER BY OpenedAtUtc DESC
        );
        IF @ShiftId IS NOT NULL
            INSERT INTO dbo.CashTxn (ShiftId, TxnType, Amount, RefTable, RefId, Notes)
            VALUES (@ShiftId, 'SALE_CASH_IN', @Amount, 'Sale', @SaleId, 'Cash payment');
    END

    -- Update sale paid and balance
    UPDATE dbo.Sale
    SET AmountPaid = AmountPaid + @Amount,
        BalanceDue = Total - (AmountPaid + @Amount)
    WHERE SaleId=@SaleId;

    DECLARE @auditShopId INT = (SELECT ShopId FROM dbo.Sale WHERE SaleId=@SaleId);
    DECLARE @details NVARCHAR(2000);
    SET @details = N'Amount=' + CAST(@Amount AS NVARCHAR(40)) + N';Method=' + ISNULL(@PaymentMethodCode,N'');
    EXEC dbo.spAudit 
        @UserId=@UserId, 
        @ShopId=@auditShopId, 
        @Action=N'SALE_ADD_PAYMENT', 
        @Entity=N'Sale', 
        @EntityId=@SaleId, 
        @Details=@details;
END
GO

/* ===============================
   POS: Finalize sale (posts stock)
   =============================== */
IF OBJECT_ID('dbo.spSale_Finalize','P') IS NOT NULL DROP PROC dbo.spSale_Finalize;
GO
CREATE PROC dbo.spSale_Finalize
    @SaleId INT,
    @UserId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ShopId INT, @Type NVARCHAR(20), @Status NVARCHAR(20), @Balance DECIMAL(18,4);
    SELECT @ShopId=ShopId, @Type=Type, @Status=Status, @Balance=BalanceDue FROM dbo.Sale WHERE SaleId=@SaleId;

    IF @Status <> 'OPEN'
        THROW 50010, 'Sale is not open', 1;

    -- For standard sale, balance must be <= 0; for layaway, can remain > 0
    IF @Type='SALE' AND @Balance > 0
        THROW 50011, 'Balance due must be zero for finalization', 1;

    BEGIN TRAN;

    -- Post stock movements and unreserve
    DECLARE @VariantId INT, @Qty DECIMAL(18,4), @lineId INT, @qtyAbs DECIMAL(18,4);

    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
        SELECT VariantId, Qty, SaleLineId FROM dbo.SaleLine WHERE SaleId=@SaleId;

    OPEN cur;
    FETCH NEXT FROM cur INTO @VariantId, @Qty, @lineId;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        -- Unreserve reserved qty (if any)
        IF @Qty > 0 AND (@Type IN ('SALE','LAYAWAY'))
        BEGIN
            UPDATE dbo.Stock SET Reserved = CASE WHEN Reserved >= @Qty THEN Reserved - @Qty ELSE 0 END
            WHERE ShopId=@ShopId AND VariantId=@VariantId;

            INSERT INTO dbo.StockTxn (ShopId, VariantId, TxnType, QtyDelta, RefTable, RefId, CreatedBy, Notes)
            VALUES (@ShopId, @VariantId, 'UNRESERVE', -@Qty, 'Sale', @SaleId, ISNULL(@UserId,0), 'Release on finalize');
        END

        -- Apply inventory delta
        SET @qtyAbs = ABS(@Qty);
        IF @Type IN ('SALE','LAYAWAY') AND @Qty > 0
        BEGIN
            -- Outbound
            MERGE dbo.Stock AS s
            USING (SELECT @ShopId AS ShopId, @VariantId AS VariantId) AS src
            ON s.ShopId=src.ShopId AND s.VariantId=src.VariantId
            WHEN MATCHED THEN UPDATE SET OnHand = s.OnHand - @qtyAbs
            WHEN NOT MATCHED THEN INSERT (ShopId, VariantId, OnHand, Reserved) VALUES (@ShopId, @VariantId, -@qtyAbs, 0);

            INSERT INTO dbo.StockTxn (ShopId, VariantId, TxnType, QtyDelta, UnitPrice, RefTable, RefId, CreatedBy)
            VALUES (@ShopId, @VariantId, 'SALE', -@qtyAbs, (SELECT UnitPrice FROM dbo.SaleLine WHERE SaleLineId=@lineId), 'Sale', @SaleId, ISNULL(@UserId,0));
        END
        ELSE IF @Type='RETURN' AND @Qty < 0
        BEGIN
            -- For return, lines should be negative qty to add back stock
            MERGE dbo.Stock AS s
            USING (SELECT @ShopId AS ShopId, @VariantId AS VariantId) AS src
            ON s.ShopId=src.ShopId AND s.VariantId=src.VariantId
            WHEN MATCHED THEN UPDATE SET OnHand = s.OnHand + @qtyAbs
            WHEN NOT MATCHED THEN INSERT (ShopId, VariantId, OnHand, Reserved) VALUES (@ShopId, @VariantId, @qtyAbs, 0);

            INSERT INTO dbo.StockTxn (ShopId, VariantId, TxnType, QtyDelta, UnitPrice, RefTable, RefId, CreatedBy)
            VALUES (@ShopId, @VariantId, 'RETURN', @qtyAbs, (SELECT UnitPrice FROM dbo.SaleLine WHERE SaleLineId=@lineId), 'Sale', @SaleId, ISNULL(@UserId,0));
        END

        FETCH NEXT FROM cur INTO @VariantId, @Qty, @lineId;
    END
    CLOSE cur;
    DEALLOCATE cur;

    -- Complete sale
    UPDATE dbo.Sale
    SET Status='COMPLETED', CompletedAtUtc=SYSUTCDATETIME()
    WHERE SaleId=@SaleId;

    DECLARE @details NVARCHAR(2000) = NULL;
    EXEC dbo.spAudit 
        @UserId=@UserId, 
        @ShopId=@ShopId, 
        @Action=N'SALE_FINALIZE', 
        @Entity=N'Sale', 
        @EntityId=@SaleId, 
        @Details=@details;

    COMMIT TRAN;
END
GO

/* ===============================
   RETURNS: Create return against a sale
   =============================== */
IF OBJECT_ID('dbo.spReturn_Create','P') IS NOT NULL DROP PROC dbo.spReturn_Create;
GO
CREATE PROC dbo.spReturn_Create
    @OriginalSaleId INT,
    @CashierId INT = NULL,
    @ReturnSaleId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ShopId INT;
    SELECT @ShopId = ShopId FROM dbo.Sale WHERE SaleId=@OriginalSaleId;

    DECLARE @doc NVARCHAR(40);
    EXEC dbo.spNextDocNo @ShopId=@ShopId, @DocNo=@doc OUTPUT;

    INSERT INTO dbo.Sale (ShopId, RegisterId, CashierId, CustomerId, DocNo, Type, Status, ReturnForSaleId)
    SELECT ShopId, RegisterId, @CashierId, CustomerId, @doc, 'RETURN', 'OPEN', SaleId
    FROM dbo.Sale WHERE SaleId=@OriginalSaleId;

    SET @ReturnSaleId = SCOPE_IDENTITY();

    DECLARE @details NVARCHAR(2000);
    SET @details = N'Original=' + CAST(@OriginalSaleId AS NVARCHAR(20));
    EXEC dbo.spAudit 
        @UserId=@CashierId, 
        @ShopId=@ShopId, 
        @Action=N'RETURN_CREATE', 
        @Entity=N'Sale', 
        @EntityId=@ReturnSaleId, 
        @Details=@details;
END
GO

/* ===============================
   RETURNS: Add line referencing original sale line (negative qty)
   =============================== */
IF OBJECT_ID('dbo.spReturn_AddLine','P') IS NOT NULL DROP PROC dbo.spReturn_AddLine;
GO
CREATE PROC dbo.spReturn_AddLine
    @ReturnSaleId INT,
    @OriginalSaleLineId INT,
    @Qty DECIMAL(18,4),
    @UserId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @VariantId INT, @UnitPrice DECIMAL(18,4), @TaxRateId INT;

    SELECT @VariantId = VariantId, @UnitPrice = UnitPrice, @TaxRateId = TaxRateId
    FROM dbo.SaleLine WHERE SaleLineId=@OriginalSaleLineId;

    -- For returns, qty should be negative; enforce
    IF @Qty > 0 SET @Qty = -@Qty;

    EXEC dbo.spSale_AddItem 
        @SaleId=@ReturnSaleId, 
        @VariantId=@VariantId, 
        @Qty=@Qty, 
        @UnitPrice=@UnitPrice, 
        @DiscountPct=0, 
        @DiscountAmount=0, 
        @TaxRateId=@TaxRateId, 
        @UserId=@UserId;

    DECLARE @auditShopId INT = (SELECT ShopId FROM dbo.Sale WHERE SaleId=@ReturnSaleId);
    DECLARE @details NVARCHAR(2000);
    SET @details = N'OrigLine=' + CAST(@OriginalSaleLineId AS NVARCHAR(20)) + N';Qty=' + CAST(@Qty AS NVARCHAR(50));
    EXEC dbo.spAudit 
        @UserId=@UserId, 
        @ShopId=@auditShopId, 
        @Action=N'RETURN_ADD_LINE', 
        @Entity=N'Sale', 
        @EntityId=@ReturnSaleId, 
        @Details=@details;
END
GO

/* ===============================
   INVENTORY: Adjust stock
   =============================== */
IF OBJECT_ID('dbo.spInventory_Adjust','P') IS NOT NULL DROP PROC dbo.spInventory_Adjust;
GO
CREATE PROC dbo.spInventory_Adjust
    @ShopId INT,
    @VariantId INT,
    @QtyDelta DECIMAL(18,4),
    @Reason NVARCHAR(120),
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    MERGE dbo.Stock AS s
    USING (SELECT @ShopId AS ShopId, @VariantId AS VariantId) AS src
    ON s.ShopId=src.ShopId AND s.VariantId=src.VariantId
    WHEN MATCHED THEN UPDATE SET OnHand = s.OnHand + @QtyDelta
    WHEN NOT MATCHED THEN INSERT (ShopId, VariantId, OnHand, Reserved) VALUES (@ShopId, @VariantId, @QtyDelta, 0);

    INSERT INTO dbo.StockTxn (ShopId, VariantId, TxnType, QtyDelta, RefTable, RefId, CreatedBy, Notes)
    VALUES (@ShopId, @VariantId, 'ADJUST', @QtyDelta, NULL, NULL, @UserId, @Reason);

    DECLARE @details NVARCHAR(2000) = @Reason;
    EXEC dbo.spAudit 
        @UserId=@UserId, 
        @ShopId=@ShopId, 
        @Action=N'INVENTORY_ADJUST', 
        @Entity=N'ProductVariant', 
        @EntityId=@VariantId, 
        @Details=@details;
END
GO

/* ===============================
   PURCHASING: Receive PO (all remaining qty)
   =============================== */
IF OBJECT_ID('dbo.spPO_ReceiveAll','P') IS NOT NULL DROP PROC dbo.spPO_ReceiveAll;
GO
CREATE PROC dbo.spPO_ReceiveAll
    @POId INT,
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ShopId INT;
    SELECT @ShopId = ShopId FROM dbo.PurchaseOrder WHERE POId=@POId;

    BEGIN TRAN;

    UPDATE dbo.PurchaseOrderLine
    SET QtyReceived = QtyOrdered
    WHERE POId=@POId;

    INSERT INTO dbo.StockTxn (ShopId, VariantId, TxnType, QtyDelta, UnitCost, RefTable, RefId, CreatedBy, Notes)
    SELECT @ShopId, pol.VariantId, 'RECEIVE', pol.QtyOrdered, pol.CostPrice, 'PurchaseOrder', @POId, @UserId, 'PO receive all'
    FROM dbo.PurchaseOrderLine pol
    WHERE pol.POId=@POId;

    MERGE dbo.Stock AS s
    USING (
        SELECT pol.VariantId, SUM(pol.QtyOrdered) AS Qty
        FROM dbo.PurchaseOrderLine pol
        WHERE pol.POId=@POId
        GROUP BY pol.VariantId
    ) AS src
    ON s.ShopId=@ShopId AND s.VariantId=src.VariantId
    WHEN MATCHED THEN UPDATE SET OnHand = s.OnHand + src.Qty
    WHEN NOT MATCHED THEN INSERT (ShopId, VariantId, OnHand, Reserved) VALUES (@ShopId, src.VariantId, src.Qty, 0);

    UPDATE dbo.PurchaseOrder
    SET Status='RECEIVED', ReceivedAtUtc=SYSUTCDATETIME()
    WHERE POId=@POId;

    DECLARE @details NVARCHAR(2000) = NULL;
    EXEC dbo.spAudit 
        @UserId=@UserId, 
        @ShopId=@ShopId, 
        @Action=N'PO_RECEIVE_ALL', 
        @Entity=N'PurchaseOrder', 
        @EntityId=@POId, 
        @Details=@details;

    COMMIT TRAN;
END
GO

/* ===============================
   SHIFTS: Open / Close
   =============================== */
IF OBJECT_ID('dbo.spShift_Open','P') IS NOT NULL DROP PROC dbo.spShift_Open;
GO
CREATE PROC dbo.spShift_Open
    @ShopId INT,
    @RegisterId INT,
    @UserId INT,
    @OpeningFloat DECIMAL(18,4),
    @ShiftId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Shift (ShopId, RegisterId, OpenedBy, OpeningFloat, Status)
    VALUES (@ShopId, @RegisterId, @UserId, @OpeningFloat, 'OPEN');

    SET @ShiftId = SCOPE_IDENTITY();

    DECLARE @details NVARCHAR(2000);
    SET @details = N'OpeningFloat=' + CAST(@OpeningFloat AS NVARCHAR(40));
    EXEC dbo.spAudit 
        @UserId=@UserId, 
        @ShopId=@ShopId, 
        @Action=N'SHIFT_OPEN', 
        @Entity=N'Shift', 
        @EntityId=@ShiftId, 
        @Details=@details;
END
GO

IF OBJECT_ID('dbo.spShift_Close','P') IS NOT NULL DROP PROC dbo.spShift_Close;
GO
CREATE PROC dbo.spShift_Close
    @ShiftId INT,
    @UserId INT,
    @ClosingCash DECIMAL(18,4)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Shift
    SET ClosedBy=@UserId, ClosedAtUtc=SYSUTCDATETIME(), ClosingCash=@ClosingCash, Status='CLOSED'
    WHERE ShiftId=@ShiftId;

    DECLARE @auditShopId INT = (SELECT ShopId FROM dbo.Shift WHERE ShiftId=@ShiftId);
    DECLARE @details NVARCHAR(2000);
    SET @details = N'ClosingCash=' + CAST(@ClosingCash AS NVARCHAR(40));
    EXEC dbo.spAudit 
        @UserId=@UserId, 
        @ShopId=@auditShopId, 
        @Action=N'SHIFT_CLOSE', 
        @Entity=N'Shift', 
        @EntityId=@ShiftId, 
        @Details=@details;
END
GO

/* ===============================
   FINANCE: Z-Report (daily by shop)
   =============================== */
IF OBJECT_ID('dbo.spReport_Z','P') IS NOT NULL DROP PROC dbo.spReport_Z;
GO
CREATE PROC dbo.spReport_Z
    @ShopId INT,
    @Date DATE
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH sales AS (
        SELECT *
        FROM dbo.Sale
        WHERE ShopId=@ShopId
          AND Status='COMPLETED'
          AND CONVERT(DATE, CompletedAtUtc) = @Date
    ),
    payments AS (
        SELECT sp.PaymentMethodId, pm.Code, SUM(sp.Amount) AS Amount
        FROM dbo.SalePayment sp
        JOIN dbo.Sale s ON s.SaleId=sp.SaleId
        JOIN dbo.PaymentMethod pm ON pm.PaymentMethodId = sp.PaymentMethodId
        WHERE s.ShopId=@ShopId
          AND s.Status='COMPLETED'
          AND CONVERT(DATE, s.CompletedAtUtc) = @Date
        GROUP BY sp.PaymentMethodId, pm.Code
    )
    SELECT
        (SELECT COUNT(1) FROM sales) AS ReceiptsCount,
        (SELECT ISNULL(SUM(Subtotal),0) FROM sales) AS Subtotal,
        (SELECT ISNULL(SUM(DiscountTotal),0) FROM sales) AS DiscountTotal,
        (SELECT ISNULL(SUM(TaxTotal),0) FROM sales) AS TaxTotal,
        (SELECT ISNULL(SUM(Total),0) FROM sales) AS Total,
        (SELECT * FROM payments FOR JSON AUTO) AS PaymentsBreakdownJson;
END
GO

/* ===============================
   CRM: Loyalty credit & redeem
   =============================== */
IF OBJECT_ID('dbo.spLoyalty_Add','P') IS NOT NULL DROP PROC dbo.spLoyalty_Add;
GO
CREATE PROC dbo.spLoyalty_Add
    @CustomerId INT,
    @ShopId INT = NULL,
    @Points DECIMAL(18,4),
    @Reason NVARCHAR(120),
    @RefTable NVARCHAR(50) = NULL,
    @RefId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- temp table capture for MERGE OUTPUT
    IF OBJECT_ID('tempdb..#tmpAcct') IS NOT NULL DROP TABLE #tmpAcct;
    CREATE TABLE #tmpAcct (LoyaltyAccountId INT);

    DECLARE @acctId INT;

    MERGE dbo.LoyaltyAccount AS t
    USING (SELECT @CustomerId AS CustomerId, @ShopId AS ShopId) AS s
    ON (t.CustomerId = s.CustomerId AND ((t.ShopId IS NULL AND s.ShopId IS NULL) OR (t.ShopId = s.ShopId)))
    WHEN MATCHED THEN UPDATE SET PointsBalance = t.PointsBalance + @Points
    WHEN NOT MATCHED THEN INSERT (CustomerId, ShopId, PointsBalance) VALUES (@CustomerId, @ShopId, @Points)
    OUTPUT inserted.LoyaltyAccountId INTO #tmpAcct;

    SELECT TOP 1 @acctId = LoyaltyAccountId FROM #tmpAcct;

    INSERT INTO dbo.LoyaltyTxn (LoyaltyAccountId, PointsDelta, Reason, RefTable, RefId)
    VALUES (@acctId, @Points, @Reason, @RefTable, @RefId);
END
GO

IF OBJECT_ID('dbo.spLoyalty_Redeem','P') IS NOT NULL DROP PROC dbo.spLoyalty_Redeem;
GO
CREATE PROC dbo.spLoyalty_Redeem
    @CustomerId INT,
    @ShopId INT = NULL,
    @Points DECIMAL(18,4),
    @Reason NVARCHAR(120),
    @RefTable NVARCHAR(50) = NULL,
    @RefId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @acctId INT = (
        SELECT LoyaltyAccountId FROM dbo.LoyaltyAccount WHERE CustomerId=@CustomerId AND ((ShopId=@ShopId) OR (ShopId IS NULL AND @ShopId IS NULL))
    );

    IF @acctId IS NULL
        THROW 50040, 'Loyalty account not found', 1;

    DECLARE @bal DECIMAL(18,4) = (SELECT PointsBalance FROM dbo.LoyaltyAccount WHERE LoyaltyAccountId=@acctId);
    IF @bal < @Points
        THROW 50041, 'Insufficient loyalty points', 1;

    UPDATE dbo.LoyaltyAccount SET PointsBalance = PointsBalance - @Points WHERE LoyaltyAccountId=@acctId;

    INSERT INTO dbo.LoyaltyTxn (LoyaltyAccountId, PointsDelta, Reason, RefTable, RefId)
    VALUES (@acctId, -@Points, @Reason, @RefTable, @RefId);
END
GO

/* ===============================
   GIFT CARDS: Issue
   =============================== */
IF OBJECT_ID('dbo.spGiftCard_Issue','P') IS NOT NULL DROP PROC dbo.spGiftCard_Issue;
GO
CREATE PROC dbo.spGiftCard_Issue
    @Amount DECIMAL(18,4),
    @ExpiresAtUtc DATETIME2(0) = NULL,
    @IssuedToCustomerId INT = NULL,
    @GiftCardCode NVARCHAR(40) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @code NVARCHAR(40) = N'GC' + CAST(ABS(CHECKSUM(NEWID())) AS NVARCHAR(38));
    SET @GiftCardCode = @code;

    INSERT INTO dbo.GiftCard (Code, InitialAmount, Balance, ExpiresAtUtc, IssuedToCustomerId, IsActive)
    VALUES (@code, @Amount, @Amount, @ExpiresAtUtc, @IssuedToCustomerId, 1);

    INSERT INTO dbo.GiftCardTxn (GiftCardId, AmountDelta, Reason)
    SELECT GiftCardId, @Amount, 'ISSUE' FROM dbo.GiftCard WHERE Code=@code;
END
GO

/* ===============================
   SECURITY: Check permission (proc)
   =============================== */
IF OBJECT_ID('dbo.spSecurity_Assert','P') IS NOT NULL DROP PROC dbo.spSecurity_Assert;
GO
CREATE PROC dbo.spSecurity_Assert
    @UserId INT,
    @ShopId INT,
    @PermissionKey NVARCHAR(120)
AS
BEGIN
    SET NOCOUNT ON;

    IF dbo.fnHasPermission(@UserId, @ShopId, @PermissionKey) = 0
        THROW 50100, 'Permission denied', 1;
END
GO
