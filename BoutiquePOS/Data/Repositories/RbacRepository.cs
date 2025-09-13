using System;
using System.Data.SqlClient;

namespace BoutiquePOS.Data.Repositories
{
    public class RbacRepository
    {
        public bool HasPermission(int userId, int shopId, string permissionKey)
        {
            using (var conn = Db.GetConnection())
            using (var cmd = new SqlCommand("SELECT dbo.fnHasPermission(@uid,@sid,@perm)", conn))
            {
                cmd.Parameters.AddWithValue("@uid", userId);
                cmd.Parameters.AddWithValue("@sid", shopId);
                cmd.Parameters.AddWithValue("@perm", permissionKey);
                var result = cmd.ExecuteScalar();
                return Convert.ToInt32(result) == 1;
            }
        }

        public void AssertPermission(int userId, int shopId, string permissionKey)
        {
            using (var conn = Db.GetConnection())
            using (var cmd = Db.Proc(conn, "dbo.spSecurity_Assert"))
            {
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@ShopId", shopId);
                cmd.Parameters.AddWithValue("@PermissionKey", permissionKey);
                cmd.ExecuteNonQuery();
            }
        }
    }
}