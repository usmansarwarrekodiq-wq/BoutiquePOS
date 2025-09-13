using System;

namespace BoutiquePOS.Data.Repositories
{
    public class InventoryRepository
    {
        public void AdjustStock(int shopId, int variantId, decimal qtyDelta, string reason, int userId)
        {
            using (var conn = Db.GetConnection())
            using (var cmd = Db.Proc(conn, "dbo.spInventory_Adjust"))
            {
                cmd.Parameters.AddWithValue("@ShopId", shopId);
                cmd.Parameters.AddWithValue("@VariantId", variantId);
                cmd.Parameters.AddWithValue("@QtyDelta", qtyDelta);
                cmd.Parameters.AddWithValue("@Reason", reason ?? string.Empty);
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.ExecuteNonQuery();
            }
        }
    }
}