using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class StockBrowserPage : Page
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
                BindStock();
                JsRefresh();
            }
        }

        private void Toast(string message)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "toast",
                "M.toast({html: " + ToJsString(message) + "});", true);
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
                "SELECT ShopId, Code + ' - ' + Name AS Label FROM dbo.Shop WHERE IsActive=1 ORDER BY Code;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    DdlShop.Items.Clear();
                    DdlShop.Items.Add(new ListItem("-- select shop --", ""));
                    while (r.Read())
                        DdlShop.Items.Add(new ListItem(Convert.ToString(r["Label"]), Convert.ToString(r["ShopId"])));
                }
            }
        }

        protected void BtnApply_Click(object sender, EventArgs e)
        {
            GVStock.PageIndex = 0;
            BindStock();
            JsRefresh();
        }

        protected void BtnClear_Click(object sender, EventArgs e)
        {
            DdlShop.SelectedIndex = 0;
            TxtSearch.Text = "";
            ChkLowOnly.Checked = false;
            TxtLowThreshold.Text = "5";
            GVStock.PageIndex = 0;
            PnlTxn.Visible = false;
            BindStock();
            JsRefresh();
        }

        private void BindStock()
        {
            int shopId = 0;
            int.TryParse(DdlShop.SelectedValue, out shopId);

            decimal threshold = 0m;
            decimal.TryParse(string.IsNullOrWhiteSpace(TxtLowThreshold.Text) ? "0" : TxtLowThreshold.Text, out threshold);
            int lowOnly = ChkLowOnly.Checked ? 1 : 0;

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT st.ShopId, st.VariantId, st.OnHand, st.Reserved,
                       (st.OnHand - st.Reserved) AS Available,
                       (sh.Code + ' - ' + sh.Name) AS ShopLabel,
                       p.Name AS ProductName, p.SKU,
                       v.VariantSku, v.Barcode,
                       CASE 
                         WHEN (st.OnHand - st.Reserved) < 0 THEN 'NEGATIVE'
                         WHEN (st.OnHand - st.Reserved) <= @thr THEN 'LOW'
                         ELSE 'OK'
                       END AS Status
                FROM dbo.Stock st
                INNER JOIN dbo.Shop sh ON sh.ShopId = st.ShopId
                INNER JOIN dbo.ProductVariant v ON v.VariantId = st.VariantId
                INNER JOIN dbo.Product p ON p.ProductId = v.ProductId
                WHERE (@shopId = 0 OR st.ShopId = @shopId)
                  AND (
                        @q IS NULL OR @q = '' OR
                        p.Name LIKE '%' + @q + '%' OR
                        p.SKU LIKE '%' + @q + '%' OR
                        v.VariantSku LIKE '%' + @q + '%' OR
                        v.Barcode LIKE '%' + @q + '%'
                      )
                  AND (
                        @lowOnly = 0 OR
                        ( (st.OnHand - st.Reserved) < 0 OR (st.OnHand - st.Reserved) <= @thr )
                      )
                ORDER BY ShopLabel, ProductName, v.VariantSku;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@shopId", shopId);
                cmd.Parameters.AddWithValue("@q", (object)TxtSearch.Text ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@thr", threshold);
                cmd.Parameters.AddWithValue("@lowOnly", lowOnly);

                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    GVStock.DataSource = dt;
                    GVStock.DataBind();
                }
            }
        }

        protected void GVStock_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GVStock.PageIndex = e.NewPageIndex;
            BindStock();
            JsRefresh();
        }

        protected void GVStock_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "select")
            {
                int i = Convert.ToInt32(e.CommandArgument);
                int shopId = Convert.ToInt32(GVStock.DataKeys[i].Values["ShopId"]);
                int variantId = Convert.ToInt32(GVStock.DataKeys[i].Values["VariantId"]);

                HfShopId.Value = Convert.ToString(shopId);
                HfVariantId.Value = Convert.ToString(variantId);
                PnlTxn.Visible = true;

                GVTxn.PageIndex = 0;
                BindTxns();
                JsRefresh();
            }
        }

        private DateTime? ParseDate(string s)
        {
            DateTime d;
            if (!string.IsNullOrWhiteSpace(s) && DateTime.TryParse(s, out d)) return d;
            return null;
        }

        private void BindTxns()
        {
            int shopId = 0, variantId = 0;
            int.TryParse(HfShopId.Value, out shopId);
            int.TryParse(HfVariantId.Value, out variantId);

            if (shopId <= 0 || variantId <= 0)
            {
                Toast("Invalid selection.");
                return;
            }

            object fromUtc = (object)(ParseDate(TxtFrom.Text) ?? (DateTime?)null) ?? DBNull.Value;
            object toUtc = (object)(ParseDate(TxtTo.Text) ?? (DateTime?)null) ?? DBNull.Value;
            string type = (TxtTxnType.Text ?? "").Trim();

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT t.CreatedAtUtc, t.TxnType, t.QtyDelta, t.UnitCost, t.UnitPrice,
                       t.RefTable, t.RefId, t.Notes,
                       u.Username AS CreatedByUser
                FROM dbo.StockTxn t
                INNER JOIN dbo.[User] u ON u.UserId = t.CreatedBy
                WHERE t.ShopId=@shopId AND t.VariantId=@variantId
                  AND (@fromUtc IS NULL OR t.CreatedAtUtc >= @fromUtc)
                  AND (@toUtc IS NULL OR t.CreatedAtUtc < DATEADD(day,1,@toUtc))
                  AND (@type IS NULL OR @type='' OR t.TxnType=@type)
                ORDER BY t.CreatedAtUtc DESC;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@shopId", shopId);
                cmd.Parameters.AddWithValue("@variantId", variantId);
                cmd.Parameters.AddWithValue("@fromUtc", fromUtc);
                cmd.Parameters.AddWithValue("@toUtc", toUtc);
                cmd.Parameters.AddWithValue("@type", (object)type ?? DBNull.Value);

                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    GVTxn.DataSource = dt;
                    GVTxn.DataBind();
                }
            }
        }

        protected void GVTxn_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GVTxn.PageIndex = e.NewPageIndex;
            BindTxns();
            JsRefresh();
        }

        protected void BtnTxnRefresh_OnClick(object sender, EventArgs e)
        {
            GVTxn.PageIndex = 0;
            BindTxns();
            JsRefresh();
        }
    }
}
