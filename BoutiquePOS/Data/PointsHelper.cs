using System;
using System.Data;
using System.Data.SqlClient;
using BoutiquePOS.Data; // Db.GetConnection(), Db.EnsureOpen(con)

public static class PointsHelper
{
    public static decimal? GetCustomerPoints(int customerId, int? shopId)
    {
        using (SqlConnection con = Db.GetConnection())
        using (SqlCommand cmd = new SqlCommand(@"
-- prefer shop-specific account, else fall back to global
SELECT TOP 1 a.PointsBalance
FROM dbo.LoyaltyAccount a
WHERE a.CustomerId=@CustomerId
  AND (
        (@ShopId IS NOT NULL AND (a.ShopId=@ShopId OR a.ShopId IS NULL))
        OR (@ShopId IS NULL AND a.ShopId IS NULL)
      )
ORDER BY CASE WHEN a.ShopId=@ShopId THEN 0 ELSE 1 END;", con))
        {
            cmd.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
            if (shopId.HasValue) cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId.Value;
            else cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = DBNull.Value;

            Db.EnsureOpen(con);
            object o = cmd.ExecuteScalar();
            if (o == null || o == DBNull.Value) return null;
            return Convert.ToDecimal(o);
        }
    }
}
