using System;
using BoutiquePOS.Data.Repositories;

namespace BoutiquePOS
{
    public partial class _Default : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e) { }

        protected void BtnPing_Click(object sender, EventArgs e)
        {
            try
            {
                using (var conn = BoutiquePOS.Data.Db.GetConnection())
                using (var cmd = new System.Data.SqlClient.SqlCommand("SELECT COUNT(1) FROM dbo.Shop", conn))
                {
                    var n = Convert.ToInt32(cmd.ExecuteScalar());
                    LblOut.Text = "Shops in DB: " + n;
                }
            }
            catch (Exception ex)
            {
                LblOut.Text = "Error: " + ex.Message;
            }
        }

        protected void BtnZ_Click(object sender, EventArgs e)
        {
            try
            {
                int shopId;
                using (var conn = BoutiquePOS.Data.Db.GetConnection())
                using (var cmd = new System.Data.SqlClient.SqlCommand("SELECT TOP 1 ShopId FROM dbo.Shop ORDER BY ShopId", conn))
                {
                    shopId = Convert.ToInt32(cmd.ExecuteScalar());
                }
                var repo = new SaleRepository();
                var z = repo.GetZReport(shopId, DateTime.UtcNow.Date);
                if (z != null)
                    LblOut.Text = $"Receipts: {z.ReceiptsCount}, Total: {z.Total:n2}";
                else
                    LblOut.Text = "No data for today.";
            }
            catch (Exception ex)
            {
                LblOut.Text = "Error: " + ex.Message;
            }
        }
    }
}