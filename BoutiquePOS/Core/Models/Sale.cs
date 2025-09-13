using System;
using System.Collections.Generic;

namespace BoutiquePOS.Core.Models
{
    public class Sale
    {
        public int SaleId { get; set; }
        public int ShopId { get; set; }
        public int? RegisterId { get; set; }
        public int? CashierId { get; set; }
        public int? CustomerId { get; set; }
        public string DocNo { get; set; }
        public string Type { get; set; }
        public string Status { get; set; }
        public decimal Subtotal { get; set; }
        public decimal DiscountTotal { get; set; }
        public decimal TaxTotal { get; set; }
        public decimal Total { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal BalanceDue { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? CompletedAtUtc { get; set; }
        public List<SaleLine> Lines { get; set; } = new List<SaleLine>();
    }

    public class SaleLine
    {
        public int SaleLineId { get; set; }
        public int SaleId { get; set; }
        public int VariantId { get; set; }
        public decimal Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal DiscountPct { get; set; }
        public decimal DiscountAmount { get; set; }
        public int? TaxRateId { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal LineTotal { get; set; }
    }

    public class ZReport
    {
        public int ReceiptsCount { get; set; }
        public decimal Subtotal { get; set; }
        public decimal DiscountTotal { get; set; }
        public decimal TaxTotal { get; set; }
        public decimal Total { get; set; }
        public string PaymentsBreakdownJson { get; set; }
    }
}