
/* =========================================================================
   POS DB - 01_schema.sql
   Target: Microsoft SQL Server
   Notes:
   - Run files in order: 01_schema.sql -> 02_seed_security.sql -> 03_procs.sql
   - All IDs are INT IDENTITY for simplicity; adjust to BIGINT as needed.
   - All timestamps are in UTC; application should convert to local time.
   ========================================================================= */

-- Recommended: create a dedicated database first (optional)
-- CREATE DATABASE POS_DB;
-- GO
-- USE POS_DB;
-- GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* ===============================
   CORE / CONFIGURATION
   =============================== */

CREATE TABLE dbo.Shop (
    ShopId           INT IDENTITY(1,1) PRIMARY KEY,
    Code             NVARCHAR(20)  NOT NULL UNIQUE,
    Name             NVARCHAR(120) NOT NULL,
    AddressLine1     NVARCHAR(200) NULL,
    AddressLine2     NVARCHAR(200) NULL,
    City             NVARCHAR(100) NULL,
    StateProvince    NVARCHAR(100) NULL,
    PostalCode       NVARCHAR(20)  NULL,
    Country          NVARCHAR(100) NULL,
    CurrencyCode     CHAR(3)       NOT NULL DEFAULT 'USD',
    TaxInclusive     BIT           NOT NULL DEFAULT 0,   -- Prices include tax?
    Phone            NVARCHAR(50)  NULL,
    Email            NVARCHAR(120) NULL,
    IsActive         BIT           NOT NULL DEFAULT 1,
    CreatedAtUtc     DATETIME2(3)  NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAtUtc     DATETIME2(3)  NULL
);
GO

CREATE TABLE dbo.Register (
    RegisterId   INT IDENTITY(1,1) PRIMARY KEY,
    ShopId       INT NOT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    Code         NVARCHAR(20)  NOT NULL,
    Name         NVARCHAR(100) NOT NULL,
    IsActive     BIT NOT NULL DEFAULT 1,
    UNIQUE (ShopId, Code)
);
GO

CREATE TABLE dbo.Device (
    DeviceId        INT IDENTITY(1,1) PRIMARY KEY,
    RegisterId      INT NOT NULL FOREIGN KEY REFERENCES dbo.Register(RegisterId),
    DeviceLabel     NVARCHAR(100) NOT NULL,
    DeviceFingerprint NVARCHAR(200) NOT NULL, -- persisted identifier from client
    IsTrusted       BIT NOT NULL DEFAULT 0,
    CreatedAtUtc    DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    UNIQUE (RegisterId, DeviceFingerprint)
);
GO

/* ===============================
   SECURITY / USERS / RBAC
   =============================== */

CREATE TABLE dbo.[User] (
    UserId        INT IDENTITY(1,1) PRIMARY KEY,
    Username      NVARCHAR(60)  NOT NULL UNIQUE,
    PasswordHash  VARBINARY(256) NOT NULL,  -- store salted hash (e.g., PBKDF2/Argon2)
    PasswordSalt  VARBINARY(128) NULL,      -- optional depending on hash algorithm
    FirstName     NVARCHAR(60)  NOT NULL,
    LastName      NVARCHAR(60)  NOT NULL,
    Email         NVARCHAR(120) NULL,
    Phone         NVARCHAR(50)  NULL,
    IsBlocked     BIT NOT NULL DEFAULT 0,
    LastLoginUtc  DATETIME2(3) NULL,
    CreatedAtUtc  DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE dbo.Role (
    RoleId     INT IDENTITY(1,1) PRIMARY KEY,
    Code       NVARCHAR(50) NOT NULL UNIQUE, -- 'ADMIN','MANAGER','CASHIER','INVENTORY'
    Name       NVARCHAR(100) NOT NULL,
    IsSystem   BIT NOT NULL DEFAULT 1
);
GO

CREATE TABLE dbo.Permission (
    PermissionId INT IDENTITY(1,1) PRIMARY KEY,
    [Key]        NVARCHAR(120) NOT NULL UNIQUE, -- e.g. 'POS.Sale.Create'
    [Group]      NVARCHAR(60)  NOT NULL,        -- e.g. 'POS','Inventory'
    [Description] NVARCHAR(300) NULL
);
GO

-- Role permissions (global)
CREATE TABLE dbo.RolePermission (
    RoleId        INT NOT NULL FOREIGN KEY REFERENCES dbo.Role(RoleId),
    PermissionId  INT NOT NULL FOREIGN KEY REFERENCES dbo.Permission(PermissionId),
    PRIMARY KEY (RoleId, PermissionId)
);
GO

-- Map users to roles per Shop (shop-scoped RBAC)
CREATE TABLE dbo.UserShopRole (
    UserId  INT NOT NULL FOREIGN KEY REFERENCES dbo.[User](UserId),
    ShopId  INT NOT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    RoleId  INT NOT NULL FOREIGN KEY REFERENCES dbo.Role(RoleId),
    PRIMARY KEY (UserId, ShopId, RoleId)
);
GO

-- Sessions (for session timeout & optional device binding)
CREATE TABLE dbo.UserSession (
    SessionId       UNIQUEIDENTIFIER NOT NULL DEFAULT NEWSEQUENTIALID() PRIMARY KEY,
    UserId          INT NOT NULL FOREIGN KEY REFERENCES dbo.[User](UserId),
    ShopId          INT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    DeviceId        INT NULL FOREIGN KEY REFERENCES dbo.Device(DeviceId),
    IssuedAtUtc     DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    ExpiresAtUtc    DATETIME2(3) NOT NULL,
    IsRevoked       BIT NOT NULL DEFAULT 0,
    LastSeenUtc     DATETIME2(3) NULL
);
GO

/* ===============================
   CATALOG / PRODUCTS
   =============================== */

CREATE TABLE dbo.Category (
    CategoryId  INT IDENTITY(1,1) PRIMARY KEY,
    ParentId    INT NULL FOREIGN KEY REFERENCES dbo.Category(CategoryId),
    Name        NVARCHAR(120) NOT NULL,
    Code        NVARCHAR(50) NULL,
    IsActive    BIT NOT NULL DEFAULT 1,
    UNIQUE (ParentId, Name)
);
GO

CREATE TABLE dbo.Product (
    ProductId     INT IDENTITY(1,1) PRIMARY KEY,
    SKU           NVARCHAR(50) NOT NULL UNIQUE,
    Name          NVARCHAR(200) NOT NULL,
    Description   NVARCHAR(MAX) NULL,
    Brand         NVARCHAR(120) NULL,
    DefaultTaxRateId INT NULL, -- FK to TaxRate
    IsActive      BIT NOT NULL DEFAULT 1,
    CreatedAtUtc  DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE dbo.ProductVariant (
    VariantId      INT IDENTITY(1,1) PRIMARY KEY,
    ProductId      INT NOT NULL FOREIGN KEY REFERENCES dbo.Product(ProductId),
    VariantSku     NVARCHAR(60) NOT NULL,
    Barcode        NVARCHAR(80) NULL,  -- EAN/UPC/Code128
    AttributesJson NVARCHAR(1000) NULL, -- e.g., {"size":"M","color":"Black"}
    BasePrice      DECIMAL(18,4) NOT NULL DEFAULT 0, -- pre-tax price (or tax-inclusive per Shop)
    CostPrice      DECIMAL(18,4) NOT NULL DEFAULT 0,
    IsActive       BIT NOT NULL DEFAULT 1,
    UNIQUE(ProductId, VariantSku),
    UNIQUE(Barcode)
);
GO

CREATE TABLE dbo.ProductCategory (
    ProductId  INT NOT NULL FOREIGN KEY REFERENCES dbo.Product(ProductId),
    CategoryId INT NOT NULL FOREIGN KEY REFERENCES dbo.Category(CategoryId),
    PRIMARY KEY (ProductId, CategoryId)
);
GO

-- Bundles & Kits (a variant can be a bundle composed of other variants)
CREATE TABLE dbo.ProductBundle (
    BundleVariantId  INT NOT NULL FOREIGN KEY REFERENCES dbo.ProductVariant(VariantId),
    ComponentVariantId INT NOT NULL FOREIGN KEY REFERENCES dbo.ProductVariant(VariantId),
    ComponentQty     DECIMAL(18,4) NOT NULL CHECK (ComponentQty > 0),
    PRIMARY KEY (BundleVariantId, ComponentVariantId)
);
GO

/* ===============================
   TAXES
   =============================== */

CREATE TABLE dbo.TaxRate (
    TaxRateId    INT IDENTITY(1,1) PRIMARY KEY,
    ShopId       INT NOT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    Name         NVARCHAR(80) NOT NULL,
    RatePercent  DECIMAL(9,4) NOT NULL CHECK (RatePercent >= 0),
    IsActive     BIT NOT NULL DEFAULT 1,
    UNIQUE (ShopId, Name)
);
GO

/* ===============================
   PROMOTIONS / COUPONS
   =============================== */

CREATE TABLE dbo.Promotion (
    PromotionId   INT IDENTITY(1,1) PRIMARY KEY,
    Name          NVARCHAR(120) NOT NULL,
    Type          NVARCHAR(30)  NOT NULL, -- 'PERCENT_OFF','AMOUNT_OFF','BOGO','COUPON'
    ShopId        INT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    StartsAtUtc   DATETIME2(3) NULL,
    EndsAtUtc     DATETIME2(3) NULL,
    IsStackable   BIT NOT NULL DEFAULT 0,
    CouponCode    NVARCHAR(40) NULL, -- if Type='COUPON'
    MinSubtotal   DECIMAL(18,4) NULL,
    PayloadJson   NVARCHAR(2000) NULL, -- flexible conditions, e.g., category, SKU list
    IsActive      BIT NOT NULL DEFAULT 1
);
GO

/* ===============================
   SUPPLIERS & PURCHASING
   =============================== */

CREATE TABLE dbo.Supplier (
    SupplierId   INT IDENTITY(1,1) PRIMARY KEY,
    Code         NVARCHAR(50) NOT NULL UNIQUE,
    Name         NVARCHAR(200) NOT NULL,
    Email        NVARCHAR(120) NULL,
    Phone        NVARCHAR(50)  NULL,
    Address      NVARCHAR(300) NULL,
    IsActive     BIT NOT NULL DEFAULT 1
);
GO

CREATE TABLE dbo.PurchaseOrder (
    POId          INT IDENTITY(1,1) PRIMARY KEY,
    ShopId        INT NOT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    SupplierId    INT NOT NULL FOREIGN KEY REFERENCES dbo.Supplier(SupplierId),
    PONumber      NVARCHAR(40) NOT NULL,
    Status        NVARCHAR(20) NOT NULL DEFAULT 'DRAFT', -- DRAFT, SENT, RECEIVED, CLOSED, CANCELLED
    OrderedAtUtc  DATETIME2(3) NULL,
    ReceivedAtUtc DATETIME2(3) NULL,
    CreatedBy     INT NOT NULL FOREIGN KEY REFERENCES dbo.[User](UserId),
    UNIQUE (ShopId, PONumber)
);
GO

CREATE TABLE dbo.PurchaseOrderLine (
    POLineId      INT IDENTITY(1,1) PRIMARY KEY,
    POId          INT NOT NULL FOREIGN KEY REFERENCES dbo.PurchaseOrder(POId),
    VariantId     INT NOT NULL FOREIGN KEY REFERENCES dbo.ProductVariant(VariantId),
    QtyOrdered    DECIMAL(18,4) NOT NULL CHECK (QtyOrdered > 0),
    QtyReceived   DECIMAL(18,4) NOT NULL DEFAULT 0,
    CostPrice     DECIMAL(18,4) NOT NULL,
    TaxRateId     INT NULL FOREIGN KEY REFERENCES dbo.TaxRate(TaxRateId)
);
GO

CREATE TABLE dbo.SupplierReturn (
    SupplierReturnId INT IDENTITY(1,1) PRIMARY KEY,
    ShopId        INT NOT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    SupplierId    INT NOT NULL FOREIGN KEY REFERENCES dbo.Supplier(SupplierId),
    RmaNumber     NVARCHAR(40) NOT NULL,
    CreatedAtUtc  DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    CreatedBy     INT NOT NULL FOREIGN KEY REFERENCES dbo.[User](UserId),
    UNIQUE (ShopId, RmaNumber)
);
GO

CREATE TABLE dbo.SupplierReturnLine (
    SupplierReturnLineId INT IDENTITY(1,1) PRIMARY KEY,
    SupplierReturnId INT NOT NULL FOREIGN KEY REFERENCES dbo.SupplierReturn(SupplierReturnId),
    VariantId     INT NOT NULL FOREIGN KEY REFERENCES dbo.ProductVariant(VariantId),
    Qty           DECIMAL(18,4) NOT NULL CHECK (Qty > 0)
);
GO

/* ===============================
   INVENTORY (Perpetual with ledger)
   =============================== */

CREATE TABLE dbo.Stock (
    ShopId     INT NOT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    VariantId  INT NOT NULL FOREIGN KEY REFERENCES dbo.ProductVariant(VariantId),
    OnHand     DECIMAL(18,4) NOT NULL DEFAULT 0,
    Reserved   DECIMAL(18,4) NOT NULL DEFAULT 0,  -- items in open sales/layaways
    PRIMARY KEY (ShopId, VariantId)
);
GO

CREATE TABLE dbo.StockTxn (
    StockTxnId   BIGINT IDENTITY(1,1) PRIMARY KEY,
    ShopId       INT NOT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    VariantId    INT NOT NULL FOREIGN KEY REFERENCES dbo.ProductVariant(VariantId),
    TxnType      NVARCHAR(30) NOT NULL, -- 'RECEIVE','SALE','RETURN','ADJUST','TRANSFER_IN','TRANSFER_OUT','COUNT_ADJUST','RESERVE','UNRESERVE'
    QtyDelta     DECIMAL(18,4) NOT NULL, -- + for inbound, - for outbound
    UnitCost     DECIMAL(18,4) NULL,     -- average or specific
    UnitPrice    DECIMAL(18,4) NULL,     -- for sales/returns
    RefTable     NVARCHAR(50) NULL,      -- e.g., 'Sale','PurchaseOrder'
    RefId        INT NULL,               -- id of the ref table
    Notes        NVARCHAR(300) NULL,
    CreatedBy    INT NOT NULL FOREIGN KEY REFERENCES dbo.[User](UserId),
    CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE dbo.StockTransfer (
    TransferId    INT IDENTITY(1,1) PRIMARY KEY,
    FromShopId    INT NOT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    ToShopId      INT NOT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    Status        NVARCHAR(20) NOT NULL DEFAULT 'DRAFT', -- DRAFT,SENT,RECEIVED,CANCELLED
    CreatedBy     INT NOT NULL FOREIGN KEY REFERENCES dbo.[User](UserId),
    CreatedAtUtc  DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    ReceivedAtUtc DATETIME2(3) NULL
);
GO

CREATE TABLE dbo.StockTransferLine (
    TransferLineId INT IDENTITY(1,1) PRIMARY KEY,
    TransferId     INT NOT NULL FOREIGN KEY REFERENCES dbo.StockTransfer(TransferId),
    VariantId      INT NOT NULL FOREIGN KEY REFERENCES dbo.ProductVariant(VariantId),
    Qty            DECIMAL(18,4) NOT NULL CHECK (Qty > 0)
);
GO

/* ===============================
   CUSTOMERS / CRM / LOYALTY
   =============================== */

CREATE TABLE dbo.CustomerGroup (
    CustomerGroupId INT IDENTITY(1,1) PRIMARY KEY,
    Code            NVARCHAR(50) NOT NULL UNIQUE, -- 'VIP','WHOLESALE'
    Name            NVARCHAR(120) NOT NULL
);
GO

CREATE TABLE dbo.Customer (
    CustomerId   INT IDENTITY(1,1) PRIMARY KEY,
    ExternalRef  NVARCHAR(60) NULL,
    FirstName    NVARCHAR(80) NOT NULL,
    LastName     NVARCHAR(80) NOT NULL,
    Email        NVARCHAR(120) NULL,
    Phone        NVARCHAR(50)  NULL,
    BirthDate    DATE NULL,
    CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    IsActive     BIT NOT NULL DEFAULT 1
);
GO

CREATE TABLE dbo.CustomerGroupMember (
    CustomerId       INT NOT NULL FOREIGN KEY REFERENCES dbo.Customer(CustomerId),
    CustomerGroupId  INT NOT NULL FOREIGN KEY REFERENCES dbo.CustomerGroup(CustomerGroupId),
    PRIMARY KEY (CustomerId, CustomerGroupId)
);
GO

CREATE TABLE dbo.LoyaltyTier (
    LoyaltyTierId INT IDENTITY(1,1) PRIMARY KEY,
    ShopId        INT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId), -- null = global
    Code          NVARCHAR(40) NOT NULL UNIQUE,
    Name          NVARCHAR(120) NOT NULL,
    PointRate     DECIMAL(18,6) NOT NULL DEFAULT 1.0, -- points per currency unit
    MinSpend      DECIMAL(18,4) NULL
);
GO

CREATE TABLE dbo.LoyaltyAccount (
    LoyaltyAccountId INT IDENTITY(1,1) PRIMARY KEY,
    CustomerId   INT NOT NULL FOREIGN KEY REFERENCES dbo.Customer(CustomerId),
    ShopId       INT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    PointsBalance DECIMAL(18,4) NOT NULL DEFAULT 0,
    TierId       INT NULL FOREIGN KEY REFERENCES dbo.LoyaltyTier(LoyaltyTierId),
    UNIQUE (CustomerId, ShopId)
);
GO

CREATE TABLE dbo.LoyaltyTxn (
    LoyaltyTxnId BIGINT IDENTITY(1,1) PRIMARY KEY,
    LoyaltyAccountId INT NOT NULL FOREIGN KEY REFERENCES dbo.LoyaltyAccount(LoyaltyAccountId),
    PointsDelta  DECIMAL(18,4) NOT NULL,
    Reason       NVARCHAR(120) NOT NULL,
    RefTable     NVARCHAR(50) NULL,
    RefId        INT NULL,
    CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE dbo.GiftCard (
    GiftCardId   INT IDENTITY(1,1) PRIMARY KEY,
    Code         NVARCHAR(40) NOT NULL UNIQUE,
    InitialAmount DECIMAL(18,4) NOT NULL CHECK (InitialAmount >= 0),
    Balance      DECIMAL(18,4) NOT NULL,
    IssuedAtUtc  DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    ExpiresAtUtc DATETIME2(0) NULL,
    IssuedToCustomerId INT NULL FOREIGN KEY REFERENCES dbo.Customer(CustomerId),
    IsActive     BIT NOT NULL DEFAULT 1
);
GO

CREATE TABLE dbo.GiftCardTxn (
    GiftCardTxnId BIGINT IDENTITY(1,1) PRIMARY KEY,
    GiftCardId  INT NOT NULL FOREIGN KEY REFERENCES dbo.GiftCard(GiftCardId),
    AmountDelta DECIMAL(18,4) NOT NULL, -- positive for load, negative for redeem
    Reason      NVARCHAR(120) NOT NULL,
    RefTable    NVARCHAR(50) NULL,
    RefId       INT NULL,
    CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

/* ===============================
   SALES / POS
   =============================== */

CREATE TABLE dbo.Sale (
    SaleId         INT IDENTITY(1,1) PRIMARY KEY,
    ShopId         INT NOT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    RegisterId     INT NULL FOREIGN KEY REFERENCES dbo.Register(RegisterId),
    CashierId      INT NULL FOREIGN KEY REFERENCES dbo.[User](UserId),
    CustomerId     INT NULL FOREIGN KEY REFERENCES dbo.Customer(CustomerId),
    DocNo          NVARCHAR(40) NOT NULL,  -- unique sale number per shop
    Type           NVARCHAR(20) NOT NULL DEFAULT 'SALE',  -- SALE, RETURN, LAYAWAY, EXCHANGE
    Status         NVARCHAR(20) NOT NULL DEFAULT 'OPEN',  -- OPEN, COMPLETED, VOIDED
    Subtotal       DECIMAL(18,4) NOT NULL DEFAULT 0,
    DiscountTotal  DECIMAL(18,4) NOT NULL DEFAULT 0,
    TaxTotal       DECIMAL(18,4) NOT NULL DEFAULT 0,
    Total          DECIMAL(18,4) NOT NULL DEFAULT 0,
    AmountPaid     DECIMAL(18,4) NOT NULL DEFAULT 0,
    BalanceDue     DECIMAL(18,4) NOT NULL DEFAULT 0,
    ReturnForSaleId INT NULL FOREIGN KEY REFERENCES dbo.Sale(SaleId), -- for returns/exchanges
    Notes          NVARCHAR(300) NULL,
    CreatedAtUtc   DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    CompletedAtUtc DATETIME2(3) NULL,
    UNIQUE (ShopId, DocNo)
);
GO

CREATE TABLE dbo.SaleLine (
    SaleLineId     INT IDENTITY(1,1) PRIMARY KEY,
    SaleId         INT NOT NULL FOREIGN KEY REFERENCES dbo.Sale(SaleId),
    VariantId      INT NOT NULL FOREIGN KEY REFERENCES dbo.ProductVariant(VariantId),
    Qty            DECIMAL(18,4) NOT NULL CHECK (Qty <> 0),
    UnitPrice      DECIMAL(18,4) NOT NULL,
    DiscountPct    DECIMAL(9,4)  NOT NULL DEFAULT 0,
    DiscountAmount DECIMAL(18,4) NOT NULL DEFAULT 0,
    TaxRateId      INT NULL FOREIGN KEY REFERENCES dbo.TaxRate(TaxRateId),
    TaxAmount      DECIMAL(18,4) NOT NULL DEFAULT 0,
    LineTotal      DECIMAL(18,4) NOT NULL DEFAULT 0,
    ParentSaleLineId INT NULL FOREIGN KEY REFERENCES dbo.SaleLine(SaleLineId) -- for bundles
);
GO

CREATE TABLE dbo.PaymentMethod (
    PaymentMethodId INT IDENTITY(1,1) PRIMARY KEY,
    Code            NVARCHAR(40) NOT NULL UNIQUE, -- 'CASH','CARD','WALLET','GIFT_CARD'
    Name            NVARCHAR(120) NOT NULL,
    IsCash          BIT NOT NULL DEFAULT 0,
    IsActive        BIT NOT NULL DEFAULT 1
);
GO

CREATE TABLE dbo.SalePayment (
    PaymentId      INT IDENTITY(1,1) PRIMARY KEY,
    SaleId         INT NOT NULL FOREIGN KEY REFERENCES dbo.Sale(SaleId),
    PaymentMethodId INT NOT NULL FOREIGN KEY REFERENCES dbo.PaymentMethod(PaymentMethodId),
    Amount         DECIMAL(18,4) NOT NULL CHECK (Amount >= 0),
    ExternalRef    NVARCHAR(120) NULL,  -- gateway txn id, last4, etc.
    GiftCardId     INT NULL FOREIGN KEY REFERENCES dbo.GiftCard(GiftCardId),
    CreatedAtUtc   DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE dbo.Receipt (
    ReceiptId     INT IDENTITY(1,1) PRIMARY KEY,
    SaleId        INT NOT NULL FOREIGN KEY REFERENCES dbo.Sale(SaleId),
    Channel       NVARCHAR(20) NOT NULL, -- 'PRINT','EMAIL','WHATSAPP','SMS'
    PayloadFormat NVARCHAR(20) NOT NULL DEFAULT 'HTML',
    Payload       NVARCHAR(MAX) NOT NULL, -- rendered receipt HTML/JSON
    SentTo        NVARCHAR(120) NULL,
    CreatedAtUtc  DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

/* ===============================
   CASH DRAWER / SHIFTS / CASHUP
   =============================== */

CREATE TABLE dbo.Shift (
    ShiftId       INT IDENTITY(1,1) PRIMARY KEY,
    ShopId        INT NOT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    RegisterId    INT NOT NULL FOREIGN KEY REFERENCES dbo.Register(RegisterId),
    OpenedBy      INT NOT NULL FOREIGN KEY REFERENCES dbo.[User](UserId),
    ClosedBy      INT NULL FOREIGN KEY REFERENCES dbo.[User](UserId),
    OpenedAtUtc   DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    ClosedAtUtc   DATETIME2(3) NULL,
    OpeningFloat  DECIMAL(18,4) NOT NULL DEFAULT 0,
    ClosingCash   DECIMAL(18,4) NULL,
    Status        NVARCHAR(20) NOT NULL DEFAULT 'OPEN' -- OPEN, CLOSED
);
GO

CREATE TABLE dbo.CashTxn (
    CashTxnId     BIGINT IDENTITY(1,1) PRIMARY KEY,
    ShiftId       INT NOT NULL FOREIGN KEY REFERENCES dbo.Shift(ShiftId),
    TxnType       NVARCHAR(30) NOT NULL, -- 'SALE_CASH_IN','PAYOUT','PAYIN','CASH_DROP','CASH_LIFT','CHANGE_GIVEN'
    Amount        DECIMAL(18,4) NOT NULL,
    Notes         NVARCHAR(200) NULL,
    RefTable      NVARCHAR(50) NULL,
    RefId         INT NULL,
    CreatedAtUtc  DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

/* ===============================
   NOTIFICATIONS / SETTINGS
   =============================== */

CREATE TABLE dbo.NotificationSetting (
    NotificationSettingId INT IDENTITY(1,1) PRIMARY KEY,
    ShopId        INT NOT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    Channel       NVARCHAR(20) NOT NULL, -- 'EMAIL','SMS','WHATSAPP'
    IsEnabled     BIT NOT NULL DEFAULT 0,
    ConfigJson    NVARCHAR(2000) NULL, -- API keys, templates, etc.
    UNIQUE (ShopId, Channel)
);
GO

CREATE TABLE dbo.ReceiptTemplate (
    ReceiptTemplateId INT IDENTITY(1,1) PRIMARY KEY,
    ShopId        INT NOT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    Name          NVARCHAR(80) NOT NULL,
    TemplateHtml  NVARCHAR(MAX) NOT NULL,
    IsDefault     BIT NOT NULL DEFAULT 0,
    UNIQUE (ShopId, Name)
);
GO

/* ===============================
   AUDIT
   =============================== */

CREATE TABLE dbo.AuditLog (
    AuditId      BIGINT IDENTITY(1,1) PRIMARY KEY,
    UserId       INT NULL FOREIGN KEY REFERENCES dbo.[User](UserId),
    ShopId       INT NULL FOREIGN KEY REFERENCES dbo.Shop(ShopId),
    Action       NVARCHAR(100) NOT NULL,     -- e.g. 'SALE_FINALIZE','INVENTORY_ADJUST'
    Entity       NVARCHAR(60)  NULL,         -- e.g. 'Sale','Product'
    EntityId     INT NULL,
    Details      NVARCHAR(2000) NULL,
    CreatedAtUtc DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

/* ===============================
   INDEXES (commonly used)
   =============================== */

-- Sales lookups
CREATE INDEX IX_Sale_Shop_Status ON dbo.Sale (ShopId, Status);
CREATE INDEX IX_Sale_CreatedAt ON dbo.Sale (CreatedAtUtc);
CREATE INDEX IX_Sale_ReturnFor ON dbo.Sale (ReturnForSaleId);

-- SaleLine lookups
CREATE INDEX IX_SaleLine_Sale ON dbo.SaleLine (SaleId);
CREATE INDEX IX_SaleLine_Variant ON dbo.SaleLine (VariantId);

-- Inventory lookups
CREATE INDEX IX_StockTxn_Shop_Variant ON dbo.StockTxn (ShopId, VariantId, CreatedAtUtc);
CREATE INDEX IX_Stock_Shop_Variant ON dbo.Stock (ShopId, VariantId);

-- Customer lookups
CREATE INDEX IX_Customer_Email ON dbo.Customer (Email);
CREATE INDEX IX_Customer_Phone ON dbo.Customer (Phone);

-- Product lookups
CREATE INDEX IX_ProductVariant_Barcode ON dbo.ProductVariant (Barcode);

-- RBAC lookups
CREATE INDEX IX_UserShopRole ON dbo.UserShopRole (UserId, ShopId);
GO
