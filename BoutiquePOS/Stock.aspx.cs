using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using BoutiquePOS.Data; // Db.GetConnection()

namespace BoutiquePOS.Web
{
    public partial class StockPage : Page
    {
        protected override void OnInit(EventArgs e)
        {
            // Required for classic WebForms validators when jquery unobtrusive might not be mapped
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindGrid();
            }

            // Re-init Materialize labels after partial postbacks
            var script = @"(function(){
                if (typeof(M) !== 'undefined' && M.updateTextFields) { M.updateTextFields(); }
                if (typeof(Sys) !== 'undefined' && Sys.WebForms && Sys.WebForms.PageRequestManager) {
                    var prm = Sys.WebForms.PageRequestManager.getInstance();
                    if(!window.__stockAjaxBound){
                        prm.add_endRequest(function(){ if (M && M.updateTextFields) M.updateTextFields(); });
                        window.__stockAjaxBound = true;
                    }
                }
            })();";
            ScriptManager.RegisterStartupScript(this, GetType(), "stock_ajax_init", script, true);
        }

        private void Toast(string message)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), Guid.NewGuid().ToString("N"),
                "Toast(" + ToJsString(message) + ");", true);
        }

        private string ToJsString(string s)
        {
            if (s == null) return "''";
            return "'" + s.Replace("\\", "\\\\").Replace("'", "\\'") + "'";
        }

        protected void BtnSearch_Click(object sender, EventArgs e)
        {
            Grid.PageIndex = 0;
            BindGrid();
        }

        protected void BtnClear_Click(object sender, EventArgs e)
        {
            TxtSearch.Text = string.Empty;
            Grid.PageIndex = 0;
            BindGrid();
        }

        protected void Grid_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            Grid.PageIndex = e.NewPageIndex;
            BindGrid();
        }

        protected void Grid_SelectedIndexChanged(object sender, EventArgs e)
        {
            var row = Grid.SelectedRow;
            if (row == null) return;

            TxtShopId.Text = row.Cells[1].Text;     // ShopId
            TxtVariantId.Text = row.Cells[2].Text;  // VariantId
            TxtOnHand.Text = row.Cells[5].Text.Replace(",", "");
            TxtReserved.Text = row.Cells[6].Text.Replace(",", "");
        }

        protected void BtnNew_Click(object sender, EventArgs e)
        {
            TxtShopId.Text = "";
            TxtVariantId.Text = "";
            TxtOnHand.Text = "0";
            TxtReserved.Text = "0";
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            int shopId, variantId;
            decimal onHand, reserved;

            if (!int.TryParse(TxtShopId.Text, out shopId) ||
                !int.TryParse(TxtVariantId.Text, out variantId) ||
                !decimal.TryParse(TxtOnHand.Text, out onHand) ||
                !decimal.TryParse(TxtReserved.Text, out reserved))
            {
                Toast("Please enter valid values.");
                return;
            }

            try
            {
                using (var con = Db.GetConnection())
                {
                    Db.EnsureOpen(con);
                    // Upsert-like behavior: try update first; if 0 rows, insert
                    using (var cmd = new SqlCommand(@"
IF EXISTS (SELECT 1 FROM dbo.Stock WHERE ShopId=@ShopId AND VariantId=@VariantId)
    UPDATE dbo.Stock SET OnHand=@OnHand, Reserved=@Reserved
    WHERE ShopId=@ShopId AND VariantId=@VariantId;
ELSE
    INSERT INTO dbo.Stock(ShopId, VariantId, OnHand, Reserved)
    VALUES (@ShopId, @VariantId, @OnHand, @Reserved);", con))
                    {
                        cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId;
                        cmd.Parameters.Add("@VariantId", SqlDbType.Int).Value = variantId;
                        cmd.Parameters.Add("@OnHand", SqlDbType.Decimal).Value = onHand;
                        cmd.Parameters.Add("@Reserved", SqlDbType.Decimal).Value = reserved;
                        cmd.ExecuteNonQuery();
                    }
                }
                Toast("Saved.");
                BindGrid();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    Toast("Duplicate key. This ShopId + VariantId already exists.");
                }
                else if (ex.Number == 547)
                {
                    Toast("Invalid reference. Ensure ShopId and VariantId exist.");
                }
                else
                {
                    Toast("Error: " + ex.Message);
                }
            }
        }

        protected void BtnDelete_Click(object sender, EventArgs e)
        {
            int shopId, variantId;
            if (!int.TryParse(TxtShopId.Text, out shopId) || !int.TryParse(TxtVariantId.Text, out variantId))
            {
                Toast("Select a row first.");
                return;
            }

            try
            {
                using (var con = Db.GetConnection())
                {
                    Db.EnsureOpen(con);
                    using (var cmd = new SqlCommand("DELETE FROM dbo.Stock WHERE ShopId=@ShopId AND VariantId=@VariantId", con))
                    {
                        cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId;
                        cmd.Parameters.Add("@VariantId", SqlDbType.Int).Value = variantId;
                        var rows = cmd.ExecuteNonQuery();
                        if (rows == 0)
                        {
                            Toast("Row not found.");
                        }
                        else
                        {
                            Toast("Deleted.");
                            BindGrid();
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547)
                {
                    Toast("Cannot delete: this stock is referenced by other records.");
                }
                else
                {
                    Toast("Error: " + ex.Message);
                }
            }
        }

        private void BindGrid()
        {
            var q = (TxtSearch.Text ?? "").Trim();

            using (var con = Db.GetConnection())
            using (var cmd = new SqlCommand(@"
SELECT s.ShopId, s.VariantId
     , pv.VariantSku
     , pv.Barcode
     , s.OnHand, s.Reserved
FROM dbo.Stock s
LEFT JOIN dbo.ProductVariant pv ON pv.VariantId = s.VariantId
WHERE (@q='' 
       OR pv.VariantSku LIKE '%'+@q+'%' 
       OR ISNULL(pv.Barcode,'') LIKE '%'+@q+'%'
       OR EXISTS(SELECT 1 FROM dbo.Product p WHERE p.ProductId=pv.ProductId AND (p.SKU LIKE '%'+@q+'%' OR p.Name LIKE '%'+@q+'%')))
ORDER BY s.ShopId, s.VariantId
OFFSET (@page * @size) ROWS FETCH NEXT @size ROWS ONLY;

SELECT COUNT(1)
FROM dbo.Stock s
LEFT JOIN dbo.ProductVariant pv ON pv.VariantId = s.VariantId
WHERE (@q='' 
       OR pv.VariantSku LIKE '%'+@q+'%' 
       OR ISNULL(pv.Barcode,'') LIKE '%'+@q+'%'
       OR EXISTS(SELECT 1 FROM dbo.Product p WHERE p.ProductId=pv.ProductId AND (p.SKU LIKE '%'+@q+'%' OR p.Name LIKE '%'+@q+'%')));", con))
            {
                Db.EnsureOpen(con);
                int page = Grid.PageIndex;
                int size = Grid.PageSize;

                cmd.Parameters.Add("@q", SqlDbType.NVarChar, 200).Value = q;
                cmd.Parameters.Add("@page", SqlDbType.Int).Value = page;
                cmd.Parameters.Add("@size", SqlDbType.Int).Value = size;

                using (var da = new SqlDataAdapter(cmd))
                {
                    var ds = new DataSet();
                    da.Fill(ds);
                    Grid.DataSource = ds.Tables[0];
                    Grid.DataBind();

                    // Keep GridView pager in sync
                    int total = Convert.ToInt32(ds.Tables[1].Rows[0][0]);
                    int lastPage = Math.Max(0, (total - 1) / size);
                    if (page > lastPage)
                    {
                        Grid.PageIndex = 0;
                        BindGrid();
                        return;
                    }
                }
            }
        }
    }
}
