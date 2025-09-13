using System;
using System.Data;
using System.Data.SqlClient;
using BoutiquePOS.Core.Models;

namespace BoutiquePOS.Data.Repositories
{
    public class SaleRepository
    {
        public (int saleId, string docNo) CreateSale(int shopId, int? registerId, int? cashierId, int? customerId, string type = "SALE")
        {
            using (var conn = Db.GetConnection())
            using (var cmd = Db.Proc(conn, "dbo.spSale_Create"))
            {
                cmd.Parameters.AddWithValue("@ShopId", shopId);
                cmd.Parameters.AddWithValue("@RegisterId", (object)registerId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@CashierId", (object)cashierId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@CustomerId", (object)customerId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Type", type ?? "SALE");

                var pDoc = new SqlParameter("@DocNo", SqlDbType.NVarChar, 40) { Direction = ParameterDirection.Output };
                var pSale = new SqlParameter("@SaleId", SqlDbType.Int) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(pDoc);
                cmd.Parameters.Add(pSale);

                cmd.ExecuteNonQuery();
                return ((int)pSale.Value, (string)pDoc.Value);
            }
        }

        public void AddItem(int saleId, int variantId, decimal qty, decimal? unitPrice, decimal discountPct, decimal discountAmount, int? taxRateId, int userId)
        {
            using (var conn = Db.GetConnection())
            using (var cmd = Db.Proc(conn, "dbo.spSale_AddItem"))
            {
                cmd.Parameters.AddWithValue("@SaleId", saleId);
                cmd.Parameters.AddWithValue("@VariantId", variantId);
                cmd.Parameters.AddWithValue("@Qty", qty);
                cmd.Parameters.AddWithValue("@UnitPrice", (object)unitPrice ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@DiscountPct", discountPct);
                cmd.Parameters.AddWithValue("@DiscountAmount", discountAmount);
                cmd.Parameters.AddWithValue("@TaxRateId", (object)taxRateId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.ExecuteNonQuery();
            }
        }

        public void AddPayment(int saleId, string methodCode, decimal amount, string externalRef, string giftCardCode, int userId)
        {
            using (var conn = Db.GetConnection())
            using (var cmd = Db.Proc(conn, "dbo.spSale_AddPayment"))
            {
                cmd.Parameters.AddWithValue("@SaleId", saleId);
                cmd.Parameters.AddWithValue("@PaymentMethodCode", methodCode);
                cmd.Parameters.AddWithValue("@Amount", amount);
                cmd.Parameters.AddWithValue("@ExternalRef", (object)externalRef ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@GiftCardCode", (object)giftCardCode ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.ExecuteNonQuery();
            }
        }

        public void FinalizeSale(int saleId, int userId)
        {
            using (var conn = Db.GetConnection())
            using (var cmd = Db.Proc(conn, "dbo.spSale_Finalize"))
            {
                cmd.Parameters.AddWithValue("@SaleId", saleId);
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.ExecuteNonQuery();
            }
        }

        public int CreateReturn(int originalSaleId, int cashierId)
        {
            using (var conn = Db.GetConnection())
            using (var cmd = Db.Proc(conn, "dbo.spReturn_Create"))
            {
                cmd.Parameters.AddWithValue("@OriginalSaleId", originalSaleId);
                cmd.Parameters.AddWithValue("@CashierId", cashierId);
                var p = new SqlParameter("@ReturnSaleId", SqlDbType.Int) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(p);
                cmd.ExecuteNonQuery();
                return (int)p.Value;
            }
        }

        public void AddReturnLine(int returnSaleId, int originalSaleLineId, decimal qty, int userId)
        {
            using (var conn = Db.GetConnection())
            using (var cmd = Db.Proc(conn, "dbo.spReturn_AddLine"))
            {
                cmd.Parameters.AddWithValue("@ReturnSaleId", returnSaleId);
                cmd.Parameters.AddWithValue("@OriginalSaleLineId", originalSaleLineId);
                cmd.Parameters.AddWithValue("@Qty", qty);
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.ExecuteNonQuery();
            }
        }

        public ZReport GetZReport(int shopId, DateTime dateUtc)
        {
            using (var conn = Db.GetConnection())
            using (var cmd = Db.Proc(conn, "dbo.spReport_Z"))
            {
                cmd.Parameters.AddWithValue("@ShopId", shopId);
                cmd.Parameters.AddWithValue("@Date", dateUtc.Date);
                using (var rdr = cmd.ExecuteReader())
                {
                    if (rdr.Read())
                    {
                        return new ZReport
                        {
                            ReceiptsCount = rdr.IsDBNull(0) ? 0 : rdr.GetInt32(0),
                            Subtotal = rdr.IsDBNull(1) ? 0 : rdr.GetDecimal(1),
                            DiscountTotal = rdr.IsDBNull(2) ? 0 : rdr.GetDecimal(2),
                            TaxTotal = rdr.IsDBNull(3) ? 0 : rdr.GetDecimal(3),
                            Total = rdr.IsDBNull(4) ? 0 : rdr.GetDecimal(4),
                            PaymentsBreakdownJson = rdr.IsDBNull(5) ? "[]" : rdr.GetString(5)
                        };
                    }
                }
            }
            return null;
        }
    }
}