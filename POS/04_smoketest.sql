/* =========================================================================
   POS DB - SMOKETEST (ULTRA-COMPATIBLE)
   Run AFTER: 01_schema.sql, 02_seed_security.sql, 03_procs.sql, 03a_fix.sql
   ========================================================================= */

SET NOCOUNT ON;

-- Resolve basic context
DECLARE @ShopId INT;
DECLARE @UserId INT;
DECLARE @RegisterId INT;

SELECT TOP 1 @ShopId = ShopId FROM dbo.Shop WHERE Code = 'MAIN';
SELECT TOP 1 @UserId = UserId FROM dbo.[User] WHERE Username = 'admin';
SELECT TOP 1 @RegisterId = RegisterId FROM dbo.Register WHERE ShopId = @ShopId;

IF @ShopId IS NULL
BEGIN
    RAISERROR('Seed shop not found. Run 02_seed_security.sql first.', 16, 1);
    RETURN;
END

PRINT 'ShopId = ' + CAST(@ShopId AS NVARCHAR(20));

/* ---------- Create sample category, product, variant ---------- */
DECLARE @catId INT;
INSERT INTO dbo.Category (Name, Code, ParentId) VALUES (N'Dresses', N'DRESS', NULL);
SET @catId = SCOPE_IDENTITY();

DECLARE @prodId INT;
INSERT INTO dbo.Product (SKU, Name, Description, DefaultTaxRateId, IsActive)
VALUES (N'SKU-1001', N'Floral Midi Dress', N'Cotton floral midi dress',
       (SELECT TOP 1 TaxRateId FROM dbo.TaxRate WHERE ShopId = @ShopId), 1);
SET @prodId = SCOPE_IDENTITY();

INSERT INTO dbo.ProductCategory (ProductId, CategoryId) VALUES (@prodId, @catId);

DECLARE @variantId INT;
INSERT INTO dbo.ProductVariant (ProductId, VariantSku, Barcode, AttributesJson, BasePrice, CostPrice, IsActive)
VALUES (@prodId, N'SKU-1001-RED-M', N'012345678905', N'{"color":"Red","size":"M"}', 6000, 3000, 1);
SET @variantId = SCOPE_IDENTITY();

-- Initial stock
EXEC dbo.spInventory_Adjust @ShopId=@ShopId, @VariantId=@variantId, @QtyDelta=10, @Reason=N'Initial load', @UserId=@UserId;

/* ---------- Open a shift ---------- */
DECLARE @ShiftId INT;
EXEC dbo.spShift_Open
     @ShopId=@ShopId, @RegisterId=@RegisterId, @UserId=@UserId,
     @OpeningFloat=5000, @ShiftId=@ShiftId OUTPUT;

/* ---------- Sale: add item, split payments, finalize ---------- */
DECLARE @SaleId INT;
DECLARE @doc NVARCHAR(40);
EXEC dbo.spSale_Create
     @ShopId=@ShopId, @RegisterId=@RegisterId, @CashierId=@UserId, @CustomerId=NULL,
     @Type='SALE', @DocNo=@doc OUTPUT, @SaleId=@SaleId OUTPUT;

EXEC dbo.spSale_AddItem
     @SaleId=@SaleId, @VariantId=@variantId, @Qty=2,
     @UnitPrice=NULL, @DiscountPct=10, @DiscountAmount=0, @TaxRateId=NULL, @UserId=@UserId;

-- First payment: cash
EXEC dbo.spSale_AddPayment
     @SaleId=@SaleId, @PaymentMethodCode='CASH', @Amount=5000,
     @ExternalRef=NULL, @GiftCardCode=NULL, @UserId=@UserId;

-- Second payment: card (remainder)
DECLARE @remainder DECIMAL(18,4);
SELECT @remainder = Total - AmountPaid FROM dbo.Sale WHERE SaleId = @SaleId;

EXEC dbo.spSale_AddPayment
     @SaleId=@SaleId, @PaymentMethodCode='CARD', @Amount=@remainder,
     @ExternalRef='CARDTXN123', @GiftCardCode=NULL, @UserId=@UserId;

EXEC dbo.spSale_Finalize @SaleId=@SaleId, @UserId=@UserId;

/* ---------- Return: 1 qty from the sale ---------- */
DECLARE @ReturnId INT;
EXEC dbo.spReturn_Create @OriginalSaleId=@SaleId, @CashierId=@UserId, @ReturnSaleId=@ReturnId OUTPUT;

DECLARE @origLine INT;
SELECT TOP 1 @origLine = SaleLineId FROM dbo.SaleLine WHERE SaleId = @SaleId;

EXEC dbo.spReturn_AddLine
     @ReturnSaleId=@ReturnId, @OriginalSaleLineId=@origLine, @Qty=1, @UserId=@UserId;

-- Compute return total and refund amount without inline expressions
DECLARE @retTotal DECIMAL(18,4);
SELECT @retTotal = Total FROM dbo.Sale WHERE SaleId = @ReturnId;

DECLARE @refundAmount DECIMAL(18,4);
SET @refundAmount = 0;
IF (@retTotal < 0)
BEGIN
    SET @refundAmount = -@retTotal;   -- make it positive
END
ELSE
BEGIN
    SET @refundAmount = @retTotal;
END

EXEC dbo.spSale_AddPayment
     @SaleId=@ReturnId, @PaymentMethodCode='CASH', @Amount=@refundAmount,
     @ExternalRef='REFUND1', @GiftCardCode=NULL, @UserId=@UserId;

EXEC dbo.spSale_Finalize @SaleId=@ReturnId, @UserId=@UserId;

/* ---------- Gift card issue + use on a new sale ---------- */
DECLARE @gcCode NVARCHAR(40);
EXEC dbo.spGiftCard_Issue @Amount=2000, @ExpiresAtUtc=NULL, @IssuedToCustomerId=NULL, @GiftCardCode=@gcCode OUTPUT;

DECLARE @SaleId2 INT;
DECLARE @doc2 NVARCHAR(40);
EXEC dbo.spSale_Create
     @ShopId=@ShopId, @RegisterId=@RegisterId, @CashierId=@UserId, @CustomerId=NULL,
     @Type='SALE', @DocNo=@doc2 OUTPUT, @SaleId=@SaleId2 OUTPUT;

EXEC dbo.spSale_AddItem
     @SaleId=@SaleId2, @VariantId=@variantId, @Qty=1, @UnitPrice=NULL,
     @DiscountPct=0, @DiscountAmount=0, @TaxRateId=NULL, @UserId=@UserId;

DECLARE @due2 DECIMAL(18,4);
SELECT @due2 = BalanceDue FROM dbo.Sale WHERE SaleId = @SaleId2;

DECLARE @gcPay DECIMAL(18,4);
SET @gcPay = 0;
IF (@due2 > 2000) SET @gcPay = 2000 ELSE SET @gcPay = @due2;

EXEC dbo.spSale_AddPayment
     @SaleId=@SaleId2, @PaymentMethodCode='GIFT_CARD', @Amount=@gcPay,
     @ExternalRef=NULL, @GiftCardCode=@gcCode, @UserId=@UserId;

DECLARE @due2b DECIMAL(18,4);
SELECT @due2b = BalanceDue FROM dbo.Sale WHERE SaleId = @SaleId2;

IF (@due2b > 0)
BEGIN
    EXEC dbo.spSale_AddPayment
         @SaleId=@SaleId2, @PaymentMethodCode='CASH', @Amount=@due2b,
         @ExternalRef=NULL, @GiftCardCode=NULL, @UserId=@UserId;
END

EXEC dbo.spSale_Finalize @SaleId=@SaleId2, @UserId=@UserId;

/* ---------- Daily Z report and close shift ---------- */
DECLARE @today DATE;
SELECT @today = CONVERT(DATE, SYSUTCDATETIME());

EXEC dbo.spReport_Z @ShopId=@ShopId, @Date=@today;

EXEC dbo.spShift_Close @ShiftId=@ShiftId, @UserId=@UserId, @ClosingCash=7000;

/* ---------- Quick sanity outputs ---------- */
SELECT TOP 10 * FROM dbo.Sale ORDER BY SaleId DESC;
SELECT TOP 10 * FROM dbo.Stock ORDER BY VariantId;
SELECT TOP 10 * FROM dbo.StockTxn ORDER BY StockTxnId DESC;
SELECT TOP 10 * FROM dbo.AuditLog ORDER BY AuditId DESC;
