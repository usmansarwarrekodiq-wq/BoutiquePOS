using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class SupplierReturns : Page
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
                BindSuppliers(null);
                BindVariants(null);
                LoadGrid();
            }
        }

        // ---------- Binding (dropdowns + filters) ----------
        private void BindShops(string filter)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT ShopId, Name FROM dbo.Shop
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

        private void BindSuppliers(string filter)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT SupplierId, Name + ISNULL(' · ' + Code,'') AS Label
FROM dbo.Supplier
WHERE IsActive=1 AND (@q IS NULL OR Name LIKE '%'+@q+'%' OR Code LIKE '%'+@q+'%')
ORDER BY Name;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@q", (object)(string.IsNullOrWhiteSpace(filter) ? null : filter) ?? DBNull.Value);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable(); da.Fill(dt);
                    DdlSupplier.DataSource = dt; DdlSupplier.DataTextField = "Label"; DdlSupplier.DataValueField = "SupplierId"; DdlSupplier.DataBind();
                    DdlSupplier.Items.Insert(0, new System.Web.UI.WebControls.ListItem("-- select --", ""));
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
        protected void TxtSupplierFilter_TextChanged(object sender, EventArgs e) { BindSuppliers(TxtSupplierFilter.Text.Trim()); }
        protected void TxtVariantFilter_TextChanged(object sender, EventArgs e) { BindVariants(TxtVariantFilter.Text.Trim()); }

        // ---------- Header CRUD ----------
        protected void BtnNew_Click(object sender, EventArgs e)
        {
            HFId.Value = string.Empty;
            if (DdlShop.Items.Count > 0) DdlShop.SelectedIndex = 0;
            if (DdlSupplier.Items.Count > 0) DdlSupplier.SelectedIndex = 0;
            TxtRma.Text = string.Empty;
            LblCreated.Text = string.Empty;

            // clear lines
            HFLineId.Value = string.Empty;
            if (DdlVariant.Items.Count > 0) DdlVariant.SelectedIndex = 0;
            TxtQty.Text = string.Empty;
            GVLines.DataSource = null; GVLines.DataBind();

            GV.SelectedIndex = -1;
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            int userId = Session["UserId"] == null ? 1 : Convert.ToInt32(Session["UserId"]);
            int shopId = Convert.ToInt32(DdlShop.SelectedValue);
            int supplierId = Convert.ToInt32(DdlSupplier.SelectedValue);
            string rma = TxtRma.Text.Trim();

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);

                if (string.IsNullOrEmpty(HFId.Value))
                {
                    // INSERT + capture new id + created timestamp
                    using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.SupplierReturn (ShopId, SupplierId, RmaNumber, CreatedAtUtc, CreatedBy)
OUTPUT INSERTED.SupplierReturnId, INSERTED.CreatedAtUtc
VALUES (@s, @sup, @rma, SYSUTCDATETIME(), @u);", con))
                    {
                        cmd.Parameters.Add("@s", SqlDbType.Int).Value = shopId;
                        cmd.Parameters.Add("@sup", SqlDbType.Int).Value = supplierId;
                        cmd.Parameters.Add("@rma", SqlDbType.NVarChar, 40).Value = rma;
                        cmd.Parameters.Add("@u", SqlDbType.Int).Value = userId;

                        try
                        {
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                if (r.Read())
                                {
                                    HFId.Value = Convert.ToInt32(r[0]).ToString();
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
UPDATE dbo.SupplierReturn
SET ShopId=@s, SupplierId=@sup, RmaNumber=@rma
WHERE SupplierReturnId=@id;", con))
                    {
                        cmd.Parameters.Add("@s", SqlDbType.Int).Value = shopId;
                        cmd.Parameters.Add("@sup", SqlDbType.Int).Value = supplierId;
                        cmd.Parameters.Add("@rma", SqlDbType.NVarChar, 40).Value = rma;
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);
                        try { cmd.ExecuteNonQuery(); Toast("Updated."); }
                        catch (SqlException ex) { HandleSqlException(ex); }
                    }
                }
            }

            LoadGrid();
            if (!string.IsNullOrEmpty(HFId.Value)) { LoadLines(); }
        }

        protected void BtnDelete_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(HFId.Value)) { Toast("Select a return first."); return; }
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.SupplierReturn WHERE SupplierReturnId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);
                try { cmd.ExecuteNonQuery(); BtnNew_Click(null, null); Toast("Deleted."); }
                catch (SqlException ex)
                {
                    if (ex.Number == 547) Toast("Can't delete: it has lines or is referenced.");
                    else throw;
                }
            }
            LoadGrid();
        }

        // ---------- Header selection & grid ----------
        private void LoadGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 500 r.SupplierReturnId, s.Name AS ShopName, sup.Name AS SupplierName, r.RmaNumber, r.CreatedAtUtc
FROM dbo.SupplierReturn r
JOIN dbo.Shop s ON s.ShopId=r.ShopId
JOIN dbo.Supplier sup ON sup.SupplierId=r.SupplierId
WHERE (@q IS NULL OR @q='' OR r.RmaNumber LIKE '%'+@q+'%' OR s.Name LIKE '%'+@q+'%' OR sup.Name LIKE '%'+@q+'%')
ORDER BY r.SupplierReturnId DESC;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@q", (object)TxtSearch.Text ?? DBNull.Value);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable(); da.Fill(dt);
                    GV.DataSource = dt; GV.DataBind();
                }
            }
            LoadLines();
        }

        protected void BtnSearch_Click(object sender, EventArgs e) { LoadGrid(); }

        protected void GV_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        { GV.PageIndex = e.NewPageIndex; LoadGrid(); }

        protected void GV_SelectedIndexChanged(object sender, EventArgs e)
        {
            int id = Convert.ToInt32(GV.SelectedDataKey.Value);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT SupplierReturnId, ShopId, SupplierId, RmaNumber, CreatedAtUtc FROM dbo.SupplierReturn WHERE SupplierReturnId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HFId.Value = r["SupplierReturnId"].ToString();
                        DdlShop.SelectedValue = Convert.ToInt32(r["ShopId"]).ToString();
                        DdlSupplier.SelectedValue = Convert.ToInt32(r["SupplierId"]).ToString();
                        TxtRma.Text = Convert.ToString(r["RmaNumber"]);
                        LblCreated.Text = "Created: " + Convert.ToDateTime(r["CreatedAtUtc"]).ToString("yyyy-MM-dd HH:mm") + " UTC";
                    }
                }
            }

            LoadLines();
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }

        // ---------- Lines CRUD ----------
        protected void BtnNewLine_Click(object sender, EventArgs e)
        {
            HFLineId.Value = string.Empty;
            if (DdlVariant.Items.Count > 0) DdlVariant.SelectedIndex = 0;
            TxtQty.Text = string.Empty;
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt2", "M.updateTextFields();", true);
        }

        protected void BtnAddLine_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(HFId.Value)) { Toast("Save header first."); return; }
            if (!Page.IsValid) return;

            int retId = Convert.ToInt32(HFId.Value);
            int variantId = Convert.ToInt32(DdlVariant.SelectedValue);
            decimal qty = Convert.ToDecimal(TxtQty.Text);

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);

                if (string.IsNullOrEmpty(HFLineId.Value))
                {
                    using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.SupplierReturnLine (SupplierReturnId, VariantId, Qty)
VALUES (@rid, @vid, @q);", con))
                    {
                        cmd.Parameters.Add("@rid", SqlDbType.Int).Value = retId;
                        cmd.Parameters.Add("@vid", SqlDbType.Int).Value = variantId;
                        cmd.Parameters.Add("@q", SqlDbType.Decimal).Value = qty;
                        try { cmd.ExecuteNonQuery(); Toast("Line added."); }
                        catch (SqlException ex)
                        {
                            if (ex.Number == 2627 || ex.Number == 2601) Toast("Duplicate line.");
                            else throw;
                        }
                    }
                }
                else
                {
                    using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.SupplierReturnLine SET VariantId=@vid, Qty=@q WHERE SupplierReturnLineId=@id;", con))
                    {
                        cmd.Parameters.Add("@vid", SqlDbType.Int).Value = variantId;
                        cmd.Parameters.Add("@q", SqlDbType.Decimal).Value = qty;
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFLineId.Value);
                        cmd.ExecuteNonQuery();
                        Toast("Line updated.");
                    }
                }
            }
            LoadLines();
            BtnNewLine_Click(null, null);
        }

        protected void BtnDeleteLine_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(HFLineId.Value)) { Toast("Select a line first."); return; }

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.SupplierReturnLine WHERE SupplierReturnLineId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFLineId.Value);
                try { cmd.ExecuteNonQuery(); Toast("Line deleted."); }
                catch (SqlException ex)
                {
                    if (ex.Number == 547) Toast("Can't delete: line is referenced.");
                    else throw;
                }
            }
            LoadLines();
            BtnNewLine_Click(null, null);
        }

        private void LoadLines()
        {
            if (GV.SelectedDataKey == null && string.IsNullOrEmpty(HFId.Value))
            { GVLines.DataSource = null; GVLines.DataBind(); return; }

            int retId = !string.IsNullOrEmpty(HFId.Value) ? Convert.ToInt32(HFId.Value) : Convert.ToInt32(GV.SelectedDataKey.Value);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT l.SupplierReturnLineId,
       (p.Name + ' — ' + v.VariantSku + ISNULL(' · ' + v.Barcode,'')) AS VariantLabel,
       l.Qty
FROM dbo.SupplierReturnLine l
JOIN dbo.ProductVariant v ON v.VariantId=l.VariantId
JOIN dbo.Product p ON p.ProductId=v.ProductId
WHERE l.SupplierReturnId=@id
ORDER BY l.SupplierReturnLineId;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = retId;
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable(); da.Fill(dt);
                    GVLines.DataSource = dt; GVLines.DataBind();
                }
            }
        }

        // ---------- Utilities ----------
        private void Toast(string msg)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), Guid.NewGuid().ToString(), "M.toast({html:'" + Server.HtmlEncode(msg) + "'});", true);
        }

        private void HandleSqlException(SqlException ex)
        {
            // Unique: (ShopId, RmaNumber)
            if (ex.Number == 2627 || ex.Number == 2601)
                Toast("Duplicate RMA for this shop.");
            else throw ex;
        }

        // Add this helper (optional but robust)
        private void EnsureVariantSelected(int variantId)
        {
            // If the variant isn't currently in the dropdown, insert it (top) so SelectedValue works.
            if (DdlVariant.Items.FindByValue(variantId.ToString()) == null)
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
SELECT v.VariantId,
       p.Name + ' — ' + v.VariantSku + ISNULL(' · ' + v.Barcode,'') AS Label
FROM dbo.ProductVariant v
JOIN dbo.Product p ON p.ProductId=v.ProductId
WHERE v.VariantId=@id;", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = variantId;
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            DdlVariant.Items.Insert(0,
                                new System.Web.UI.WebControls.ListItem(
                                    Convert.ToString(r["Label"]),
                                    Convert.ToInt32(r["VariantId"]).ToString()));
                        }
                    }
                }
            }
            DdlVariant.SelectedValue = variantId.ToString();
        }

        // MISSING HANDLER 1: paging for lines grid
        protected void GVLines_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            GVLines.PageIndex = e.NewPageIndex;
            LoadLines();
        }

        // MISSING HANDLER 2: select line -> load into editor
        protected void GVLines_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (GVLines.SelectedDataKey == null) return;
            int lineId = Convert.ToInt32(GVLines.SelectedDataKey.Value);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(
                "SELECT SupplierReturnLineId, VariantId, Qty FROM dbo.SupplierReturnLine WHERE SupplierReturnLineId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = lineId;
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HFLineId.Value = r["SupplierReturnLineId"].ToString();

                        int variantId = Convert.ToInt32(r["VariantId"]);
                        // make sure the dropdown contains this variant, then select it
                        EnsureVariantSelected(variantId);

                        TxtQty.Text = Convert.ToDecimal(r["Qty"]).ToString("0.####");
                    }
                }
            }

            // keep Materialize labels aligned after async postback
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxtLines", "M.updateTextFields();", true);
        }

    }
}
