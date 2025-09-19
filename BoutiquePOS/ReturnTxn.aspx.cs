using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class ReturnTxnPage : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadShops();
                BindReturns();
                JsRefresh();
            }
        }

        private void Toast(string message)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "toast",
                "M.toast({html:" + ToJsString(message) + "});", true);
        }

        private string ToJsString(string s)
        {
            if (s == null) s = "";
            return "'" + s.Replace("\\", "\\\\").Replace("'", "\\'") + "'";
        }

        private void JsRefresh()
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "mupd",
                "setTimeout(function(){M.updateTextFields();},0);", true);
        }

        private void LoadShops()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(
                "SELECT ShopId, Code + ' - ' + Name AS Label FROM dbo.Shop ORDER BY Code;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    DdlShop.Items.Clear();
                    DdlShop.Items.Add(new ListItem("-- any shop --", ""));
                    while (r.Read())
                        DdlShop.Items.Add(new ListItem(Convert.ToString(r["Label"]), Convert.ToString(r["ShopId"])));
                }
            }
        }

        protected void BtnApply_Click(object sender, EventArgs e)
        {
            GV.PageIndex = 0;
            PnlDetails.Visible = false;
            BindReturns();
            JsRefresh();
        }

        protected void BtnClear_Click(object sender, EventArgs e)
        {
            DdlShop.SelectedIndex = 0;
            TxtCustomer.Text = "";
            TxtFrom.Text = "";
            TxtTo.Text = "";
            TxtDocNo.Text = "";
            GV.PageIndex = 0;
            PnlDetails.Visible = false;
            BindReturns();
            JsRefresh();
        }

        private DateTime? ParseDate(string s)
        {
            DateTime d;
            if (!string.IsNullOrWhiteSpace(s) && DateTime.TryParse(s, out d)) return d;
            return null;
        }

        private void BindReturns()
        {
            int shopId = 0;
            int.TryParse(DdlShop.SelectedValue, out shopId);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT sa.SaleId, sa.DocNo, sa.CreatedAtUtc, sa.Total, sa.Status, sa.ShopId,
                       (sh.Code + ' - ' + sh.Name) AS ShopLabel,
                       r.Code AS RegisterCode,
                       ISNULL(c.FirstName,'') + CASE WHEN ISNULL(c.LastName,'')<>'' THEN ' ' + c.LastName ELSE '' END
                           + CASE WHEN ISNULL(c.Phone,'')<>'' THEN ' | ' + c.Phone ELSE '' END
                           + CASE WHEN ISNULL(c.Email,'')<>'' THEN ' | ' + c.Email ELSE '' END AS CustomerLabel
                FROM dbo.Sale sa
                INNER JOIN dbo.Register r ON r.RegisterId = sa.RegisterId
                INNER JOIN dbo.Shop sh ON sh.ShopId = sa.ShopId
                LEFT JOIN dbo.Customer c ON c.CustomerId = sa.CustomerId
                WHERE sa.[Type]='RETURN'
                  AND (@shopId=0 OR sa.ShopId=@shopId)
                  AND (@doc IS NULL OR @doc='' OR sa.DocNo=@doc)
                  AND (@fromUtc IS NULL OR sa.CreatedAtUtc >= @fromUtc)
                  AND (@toUtc IS NULL OR sa.CreatedAtUtc < DATEADD(day,1,@toUtc))
                  AND (
                        @cust IS NULL OR @cust='' OR
                        (ISNULL(c.FirstName,'') + ' ' + ISNULL(c.LastName,'')) LIKE '%' + @cust + '%' OR
                        ISNULL(c.Phone,'') LIKE '%' + @cust + '%' OR
                        ISNULL(c.Email,'') LIKE '%' + @cust + '%'
                      )
                ORDER BY sa.SaleId DESC;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@shopId", shopId);
                cmd.Parameters.AddWithValue("@doc", (object)TxtDocNo.Text ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@fromUtc", (object)(ParseDate(TxtFrom.Text) ?? (DateTime?)null) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@toUtc", (object)(ParseDate(TxtTo.Text) ?? (DateTime?)null) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@cust", (object)TxtCustomer.Text ?? DBNull.Value);

                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    // Badge-ify status for grid (simple text here; badge is applied in details)
                    GV.DataSource = dt;
                    GV.DataBind();
                }
            }
        }

        protected void GV_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GV.PageIndex = e.NewPageIndex;
            BindReturns();
            JsRefresh();
        }

        protected void GV_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "select")
            {
                int i = Convert.ToInt32(e.CommandArgument);
                int saleId = Convert.ToInt32(GV.DataKeys[i].Values["SaleId"]);
                int shopId = Convert.ToInt32(GV.DataKeys[i].Values["ShopId"]);

                HfSaleId.Value = Convert.ToString(saleId);
                HfShopId.Value = Convert.ToString(shopId);

                BindLines();
                BindStockTxns();
                PnlDetails.Visible = true;
                JsRefresh();
            }
        }

        private void BindLines()
        {
            int saleId = 0;
            int.TryParse(HfSaleId.Value, out saleId);
            if (saleId <= 0) return;

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT sl.SaleLineId, sl.Qty, sl.UnitPrice, sl.LineTotal,
                       p.Name AS ProductName, v.VariantSku
                FROM dbo.SaleLine sl
                INNER JOIN dbo.ProductVariant v ON v.VariantId = sl.VariantId
                INNER JOIN dbo.Product p ON p.ProductId = v.ProductId
                WHERE sl.SaleId=@sid
                ORDER BY sl.SaleLineId;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@sid", saleId);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    GVLines.DataSource = dt;
                    GVLines.DataBind();
                }
            }
        }

        private void BindStockTxns()
        {
            int saleId = 0, shopId = 0;
            int.TryParse(HfSaleId.Value, out saleId);
            int.TryParse(HfShopId.Value, out shopId);
            if (saleId <= 0 || shopId <= 0) return;

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT t.CreatedAtUtc, t.TxnType, t.QtyDelta, t.UnitPrice, t.RefTable, t.RefId, t.Notes,
                       v.VariantSku
                FROM dbo.StockTxn t
                INNER JOIN dbo.ProductVariant v ON v.VariantId=t.VariantId
                WHERE t.ShopId=@shopId
                  AND t.RefTable='Sale' AND t.RefId=@saleId
                ORDER BY t.CreatedAtUtc DESC;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@shopId", shopId);
                cmd.Parameters.AddWithValue("@saleId", saleId);

                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    GVStockTxn.DataSource = dt;
                    GVStockTxn.DataBind();
                }
            }
        }

        protected void GVLines_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GVLines.PageIndex = e.NewPageIndex;
            BindLines();
            JsRefresh();
        }

        protected void GVStockTxn_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GVStockTxn.PageIndex = e.NewPageIndex;
            BindStockTxns();
            JsRefresh();
        }
    }
}
