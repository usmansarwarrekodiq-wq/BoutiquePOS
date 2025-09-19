using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class StockTransactions : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindShops(null);
                BindVariants(null);
                LoadGrid();
            }
        }

        // ---------- Dropdown binding with type-to-filter ----------
        private void BindShops(string filter)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT ShopId, Name
FROM dbo.Shop
WHERE IsActive=1 AND (@q IS NULL OR Name LIKE '%'+@q+'%' OR Code LIKE '%'+@q+'%')
ORDER BY Name;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@q", (object)(string.IsNullOrWhiteSpace(filter) ? null : filter) ?? DBNull.Value);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable(); da.Fill(dt);
                    DdlShop.DataSource = dt; DdlShop.DataTextField = "Name"; DdlShop.DataValueField = "ShopId"; DdlShop.DataBind();
                    DdlShop.Items.Insert(0, new System.Web.UI.WebControls.ListItem("-- select --", ""));
                }
            }
        }

        private void BindVariants(string filter)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 500 v.VariantId,
       p.Name + ' — ' + v.VariantSku + ISNULL(' · ' + v.Barcode,'') AS Label
FROM dbo.ProductVariant v
JOIN dbo.Product p ON p.ProductId = v.ProductId
WHERE v.IsActive=1 AND (@q IS NULL OR p.Name LIKE '%'+@q+'%' OR v.VariantSku LIKE '%'+@q+'%' OR v.Barcode LIKE '%'+@q+'%')
ORDER BY p.Name, v.VariantSku;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@q", (object)(string.IsNullOrWhiteSpace(filter) ? null : filter) ?? DBNull.Value);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable(); da.Fill(dt);
                    DdlVariant.DataSource = dt; DdlVariant.DataTextField = "Label"; DdlVariant.DataValueField = "VariantId"; DdlVariant.DataBind();
                    DdlVariant.Items.Insert(0, new System.Web.UI.WebControls.ListItem("-- select --", ""));
                }
            }
        }

        // filters (autofill-style)
        protected void TxtShopFilter_TextChanged(object sender, EventArgs e) { BindShops(TxtShopFilter.Text.Trim()); }
        protected void TxtVariantFilter_TextChanged(object sender, EventArgs e) { BindVariants(TxtVariantFilter.Text.Trim()); }

        // ---------- Grid ----------
        private void LoadGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 800 t.StockTxnId, s.Name AS ShopName,
       (p.Name + ' — ' + v.VariantSku + ISNULL(' · ' + v.Barcode,'')) AS VariantLabel,
       t.TxnType, t.QtyDelta, t.UnitCost, t.UnitPrice, t.Notes, t.CreatedAtUtc
FROM dbo.StockTxn t
JOIN dbo.Shop s ON s.ShopId = t.ShopId
JOIN dbo.ProductVariant v ON v.VariantId = t.VariantId
JOIN dbo.Product p ON p.ProductId = v.ProductId
WHERE (@q IS NULL OR @q='' OR s.Name LIKE '%'+@q+'%' OR p.Name LIKE '%'+@q+'%' OR v.VariantSku LIKE '%'+@q+'%' OR t.Notes LIKE '%'+@q+'%')
  AND (@type IS NULL OR @type='' OR t.TxnType=@type)
ORDER BY t.StockTxnId DESC;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@q", (object)TxtSearch.Text ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@type", (object)DdlTypeFilter.SelectedValue ?? DBNull.Value);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable(); da.Fill(dt);
                    GV.DataSource = dt; GV.DataBind();
                }
            }
        }

        protected void BtnSearch_Click(object sender, EventArgs e) { LoadGrid(); }
        protected void GV_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        { GV.PageIndex = e.NewPageIndex; LoadGrid(); }

        protected void GV_SelectedIndexChanged(object sender, EventArgs e)
        {
            int id = Convert.ToInt32(GV.SelectedDataKey.Value);
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT StockTxnId, ShopId, VariantId, TxnType, QtyDelta, UnitCost, UnitPrice, RefTable, RefId, Notes, CreatedAtUtc
FROM dbo.StockTxn WHERE StockTxnId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.BigInt).Value = id;
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HFId.Value = r["StockTxnId"].ToString();
                        EnsureShopSelected(Convert.ToInt32(r["ShopId"]));
                        EnsureVariantSelected(Convert.ToInt32(r["VariantId"]));
                        DdlType.SelectedValue = Convert.ToString(r["TxnType"]);
                        TxtQtyDelta.Text = Convert.ToDecimal(r["QtyDelta"]).ToString("0.####");
                        TxtUnitCost.Text = r["UnitCost"] == DBNull.Value ? "" : Convert.ToDecimal(r["UnitCost"]).ToString("0.####");
                        TxtUnitPrice.Text = r["UnitPrice"] == DBNull.Value ? "" : Convert.ToDecimal(r["UnitPrice"]).ToString("0.####");
                        TxtRefTable.Text = r["RefTable"] == DBNull.Value ? "" : Convert.ToString(r["RefTable"]);
                        TxtRefId.Text = r["RefId"] == DBNull.Value ? "" : Convert.ToInt32(r["RefId"]).ToString();
                        TxtNotes.Text = r["Notes"] == DBNull.Value ? "" : Convert.ToString(r["Notes"]);
                        LblCreated.Text = "Created: " + Convert.ToDateTime(r["CreatedAtUtc"]).ToString("yyyy-MM-dd HH:mm") + " UTC";
                    }
                }
            }
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }

        // ---------- CRUD ----------
        protected void BtnNew_Click(object sender, EventArgs e)
        {
            HFId.Value = string.Empty;
            if (DdlShop.Items.Count > 0) DdlShop.SelectedIndex = 0;
            if (DdlVariant.Items.Count > 0) DdlVariant.SelectedIndex = 0;
            DdlType.SelectedValue = "ADJUSTMENT";
            TxtQtyDelta.Text = ""; TxtUnitCost.Text = ""; TxtUnitPrice.Text = "";
            TxtRefTable.Text = ""; TxtRefId.Text = ""; TxtNotes.Text = "";
            LblCreated.Text = "";
            GV.SelectedIndex = -1;
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt2", "M.updateTextFields();", true);
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            if (string.IsNullOrEmpty(DdlShop.SelectedValue)) { Toast("Select a shop."); return; }
            if (string.IsNullOrEmpty(DdlVariant.SelectedValue)) { Toast("Select a variant."); return; }

            int userId = Session["UserId"] == null ? 0 : Convert.ToInt32(Session["UserId"]);
            int shopId = Convert.ToInt32(DdlShop.SelectedValue);
            int variantId = Convert.ToInt32(DdlVariant.SelectedValue);
            string type = DdlType.SelectedValue;
            decimal qtyDelta = Convert.ToDecimal(TxtQtyDelta.Text);

            decimal? unitCost = string.IsNullOrWhiteSpace(TxtUnitCost.Text) ? (decimal?)null : Convert.ToDecimal(TxtUnitCost.Text);
            decimal? unitPrice = string.IsNullOrWhiteSpace(TxtUnitPrice.Text) ? (decimal?)null : Convert.ToDecimal(TxtUnitPrice.Text);
            string refTable = string.IsNullOrWhiteSpace(TxtRefTable.Text) ? null : TxtRefTable.Text.Trim();
            int? refId = string.IsNullOrWhiteSpace(TxtRefId.Text) ? (int?)null : Convert.ToInt32(TxtRefId.Text);
            string notes = string.IsNullOrWhiteSpace(TxtNotes.Text) ? null : TxtNotes.Text.Trim();

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);

                if (string.IsNullOrEmpty(HFId.Value))
                {
                    // INSERT and capture new id + timestamp
                    using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.StockTxn (ShopId, VariantId, TxnType, QtyDelta, UnitCost, UnitPrice, RefTable, RefId, Notes, CreatedBy, CreatedAtUtc)
OUTPUT INSERTED.StockTxnId, INSERTED.CreatedAtUtc
VALUES (@s, @v, @t, @q, @uc, @up, @rt, @rid, @n, @u, SYSUTCDATETIME());", con))
                    {
                        cmd.Parameters.Add("@s", SqlDbType.Int).Value = shopId;
                        cmd.Parameters.Add("@v", SqlDbType.Int).Value = variantId;
                        cmd.Parameters.Add("@t", SqlDbType.NVarChar, 30).Value = type;
                        cmd.Parameters.Add("@q", SqlDbType.Decimal).Value = qtyDelta;
                        cmd.Parameters.Add("@uc", SqlDbType.Decimal).Value = (object)unitCost ?? DBNull.Value;
                        cmd.Parameters.Add("@up", SqlDbType.Decimal).Value = (object)unitPrice ?? DBNull.Value;
                        cmd.Parameters.Add("@rt", SqlDbType.NVarChar, 50).Value = (object)refTable ?? DBNull.Value;
                        cmd.Parameters.Add("@rid", SqlDbType.Int).Value = (object)refId ?? DBNull.Value;
                        cmd.Parameters.Add("@n", SqlDbType.NVarChar, 300).Value = (object)notes ?? DBNull.Value;
                        cmd.Parameters.Add("@u", SqlDbType.Int).Value = userId;

                        try
                        {
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                if (r.Read())
                                {
                                    HFId.Value = Convert.ToInt64(r[0]).ToString();
                                    LblCreated.Text = "Created: " + Convert.ToDateTime(r[1]).ToString("yyyy-MM-dd HH:mm") + " UTC";
                                }
                            }
                            Toast("Saved.");
                        }
                        catch (SqlException ex) { HandleSqlException(ex); }
                    }
                }
                else
                {
                    using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.StockTxn
SET ShopId=@s, VariantId=@v, TxnType=@t, QtyDelta=@q, UnitCost=@uc, UnitPrice=@up, RefTable=@rt, RefId=@rid, Notes=@n
WHERE StockTxnId=@id;", con))
                    {
                        cmd.Parameters.Add("@s", SqlDbType.Int).Value = shopId;
                        cmd.Parameters.Add("@v", SqlDbType.Int).Value = variantId;
                        cmd.Parameters.Add("@t", SqlDbType.NVarChar, 30).Value = type;
                        cmd.Parameters.Add("@q", SqlDbType.Decimal).Value = qtyDelta;
                        cmd.Parameters.Add("@uc", SqlDbType.Decimal).Value = (object)unitCost ?? DBNull.Value;
                        cmd.Parameters.Add("@up", SqlDbType.Decimal).Value = (object)unitPrice ?? DBNull.Value;
                        cmd.Parameters.Add("@rt", SqlDbType.NVarChar, 50).Value = (object)refTable ?? DBNull.Value;
                        cmd.Parameters.Add("@rid", SqlDbType.Int).Value = (object)refId ?? DBNull.Value;
                        cmd.Parameters.Add("@n", SqlDbType.NVarChar, 300).Value = (object)notes ?? DBNull.Value;
                        cmd.Parameters.Add("@id", SqlDbType.BigInt).Value = Convert.ToInt64(HFId.Value);
                        try { cmd.ExecuteNonQuery(); Toast("Updated."); }
                        catch (SqlException ex) { HandleSqlException(ex); }
                    }
                }
            }

            LoadGrid();
        }

        protected void BtnDelete_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(HFId.Value)) { Toast("Select a row first."); return; }
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.StockTxn WHERE StockTxnId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.BigInt).Value = Convert.ToInt64(HFId.Value);
                try { cmd.ExecuteNonQuery(); BtnNew_Click(null, null); Toast("Deleted."); }
                catch (SqlException ex)
                {
                    if (ex.Number == 547) Toast("Can't delete: referenced by another record.");
                    else throw;
                }
            }
            LoadGrid();
        }

        // ---------- Helpers ----------
        private void EnsureVariantSelected(int variantId)
        {
            if (DdlVariant.Items.FindByValue(variantId.ToString()) == null)
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
SELECT v.VariantId, p.Name + ' — ' + v.VariantSku + ISNULL(' · ' + v.Barcode,'') AS Label
FROM dbo.ProductVariant v JOIN dbo.Product p ON p.ProductId=v.ProductId
WHERE v.VariantId=@id;", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = variantId;
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            DdlVariant.Items.Insert(0, new System.Web.UI.WebControls.ListItem(
                                Convert.ToString(r["Label"]), Convert.ToInt32(r["VariantId"]).ToString()));
                        }
                    }
                }
            }
            DdlVariant.SelectedValue = variantId.ToString();
        }

        private void EnsureShopSelected(int shopId)
        {
            if (DdlShop.Items.FindByValue(shopId.ToString()) == null)
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand("SELECT ShopId, Name FROM dbo.Shop WHERE ShopId=@id;", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = shopId;
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            DdlShop.Items.Insert(0, new System.Web.UI.WebControls.ListItem(
                                Convert.ToString(r["Name"]), Convert.ToInt32(r["ShopId"]).ToString()));
                        }
                    }
                }
            }
            DdlShop.SelectedValue = shopId.ToString();
        }

        private void Toast(string msg)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), Guid.NewGuid().ToString(), "M.toast({html:'" + Server.HtmlEncode(msg) + "'});", true);
        }

        private void HandleSqlException(SqlException ex)
        {
            if (ex.Number == 2627 || ex.Number == 2601) Toast("Duplicate not allowed.");
            else throw ex;
        }
    }
}
