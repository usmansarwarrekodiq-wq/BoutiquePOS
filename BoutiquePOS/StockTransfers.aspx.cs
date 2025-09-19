using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class StockTransfers : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindShops();
                BindVariants(null);
                LoadGrid();
                BtnMarkReceived.Enabled = false;
            }
        }

        // ---- Binding (dropdowns with autofill support) ----
        private void BindShops(string filter = null)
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

                    DdlFromShop.DataSource = dt; DdlFromShop.DataTextField = "Name"; DdlFromShop.DataValueField = "ShopId"; DdlFromShop.DataBind();
                    DdlFromShop.Items.Insert(0, new System.Web.UI.WebControls.ListItem("-- select --", ""));

                    DdlToShop.DataSource = dt; DdlToShop.DataTextField = "Name"; DdlToShop.DataValueField = "ShopId"; DdlToShop.DataBind();
                    DdlToShop.Items.Insert(0, new System.Web.UI.WebControls.ListItem("-- select --", ""));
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

        // ---- Filters (autofill text boxes trigger a rebind) ----
        protected void TxtFromShopFilter_TextChanged(object sender, EventArgs e) { BindShops(TxtFromShopFilter.Text.Trim()); }
        protected void TxtToShopFilter_TextChanged(object sender, EventArgs e) { BindShops(TxtToShopFilter.Text.Trim()); }
        protected void TxtVariantFilter_TextChanged(object sender, EventArgs e) { BindVariants(TxtVariantFilter.Text.Trim()); }

        // ---- Grid loading ----
        private void LoadGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 500 t.TransferId, fs.Name AS FromShop, ts.Name AS ToShop, t.Status, t.CreatedAtUtc, t.ReceivedAtUtc
FROM dbo.StockTransfer t
JOIN dbo.Shop fs ON fs.ShopId=t.FromShopId
JOIN dbo.Shop ts ON ts.ShopId=t.ToShopId
WHERE (@q IS NULL OR @q='' OR fs.Name LIKE '%'+@q+'%' OR ts.Name LIKE '%'+@q+'%' OR t.Status LIKE '%'+@q+'%')
  AND (@s IS NULL OR @s='' OR t.Status=@s)
ORDER BY t.TransferId DESC;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@q", (object)TxtSearch.Text ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@s", (object)DdlStatusFilter.SelectedValue ?? DBNull.Value);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable(); da.Fill(dt);
                    GV.DataSource = dt; GV.DataBind();
                }
            }
            LoadLines(); // lines for selected (if any)
        }

        protected void BtnSearch_Click(object sender, EventArgs e) { LoadGrid(); }

        protected void GV_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        { GV.PageIndex = e.NewPageIndex; LoadGrid(); }

        protected void GV_SelectedIndexChanged(object sender, EventArgs e)
        {
            int id = Convert.ToInt32(GV.SelectedDataKey.Value);
            LoadHeader(id);
            LoadLines();
            BtnMarkReceived.Enabled = true;
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }

        private void LoadHeader(int id)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TransferId, FromShopId, ToShopId, Status, CreatedAtUtc, ReceivedAtUtc
FROM dbo.StockTransfer WHERE TransferId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HFId.Value = r["TransferId"].ToString();
                        DdlFromShop.SelectedValue = Convert.ToInt32(r["FromShopId"]).ToString();
                        DdlToShop.SelectedValue = Convert.ToInt32(r["ToShopId"]).ToString();
                        DdlStatus.SelectedValue = Convert.ToString(r["Status"]);
                        LblCreated.Text = "Created: " + Convert.ToDateTime(r["CreatedAtUtc"]).ToString("yyyy-MM-dd HH:mm") + " UTC";
                        LblReceived.Text = r["ReceivedAtUtc"] == DBNull.Value ? "Not received" : ("Received: " + Convert.ToDateTime(r["ReceivedAtUtc"]).ToString("yyyy-MM-dd HH:mm") + " UTC");
                    }
                }
            }
        }

        private void LoadLines()
        {
            if (GV.SelectedDataKey == null && string.IsNullOrEmpty(HFId.Value))
            { GVLines.DataSource = null; GVLines.DataBind(); return; }

            int transferId = !string.IsNullOrEmpty(HFId.Value) ? Convert.ToInt32(HFId.Value) : Convert.ToInt32(GV.SelectedDataKey.Value);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT l.TransferLineId,
       (p.Name + ' — ' + v.VariantSku + ISNULL(' · ' + v.Barcode,'')) AS VariantLabel,
       l.Qty
FROM dbo.StockTransferLine l
JOIN dbo.ProductVariant v ON v.VariantId=l.VariantId
JOIN dbo.Product p ON p.ProductId=v.ProductId
WHERE l.TransferId=@id
ORDER BY l.TransferLineId;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = transferId;
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable(); da.Fill(dt);
                    GVLines.DataSource = dt; GVLines.DataBind();
                }
            }
        }

        protected void GVLines_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        { GVLines.PageIndex = e.NewPageIndex; LoadLines(); }

        protected void GVLines_SelectedIndexChanged(object sender, EventArgs e)
        {
            int lineId = Convert.ToInt32(GVLines.SelectedDataKey.Value);
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT TransferLineId, VariantId, Qty FROM dbo.StockTransferLine WHERE TransferLineId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = lineId;
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HFLineId.Value = r["TransferLineId"].ToString();
                        DdlVariant.SelectedValue = Convert.ToInt32(r["VariantId"]).ToString();
                        TxtQty.Text = Convert.ToDecimal(r["Qty"]).ToString("0.####");
                    }
                }
            }
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt2", "M.updateTextFields();", true);
        }

        // ---- Commands: Header ----
        protected void BtnNew_Click(object sender, EventArgs e)
        {
            HFId.Value = string.Empty;
            DdlFromShop.SelectedIndex = 0;
            DdlToShop.SelectedIndex = 0;
            DdlStatus.SelectedValue = "DRAFT";
            LblCreated.Text = ""; LblReceived.Text = "";
            GV.SelectedIndex = -1;
            BtnMarkReceived.Enabled = false;

            // clear lines
            HFLineId.Value = string.Empty;
            DdlVariant.SelectedIndex = 0; TxtQty.Text = "";
            GVLines.DataSource = null; GVLines.DataBind();
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            int userId = Session["UserId"] == null ? 1 : Convert.ToInt32(Session["UserId"]);
            if (string.IsNullOrEmpty(DdlFromShop.SelectedValue) || string.IsNullOrEmpty(DdlToShop.SelectedValue))
            { Toast("Select both shops."); return; }

            int fromShopId = Convert.ToInt32(DdlFromShop.SelectedValue);
            int toShopId = Convert.ToInt32(DdlToShop.SelectedValue);
            if (fromShopId == toShopId) { Toast("From/To shop must be different."); return; }

            string status = DdlStatus.SelectedValue;

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);

                if (string.IsNullOrEmpty(HFId.Value))
                {
                    // NEW RECORD: capture ID and created timestamp
                    using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.StockTransfer (FromShopId, ToShopId, Status, CreatedBy, CreatedAtUtc)
OUTPUT INSERTED.TransferId, INSERTED.CreatedAtUtc
VALUES (@f, @t, @s, @u, SYSUTCDATETIME());", con))
                    {
                        cmd.Parameters.Add("@f", SqlDbType.Int).Value = fromShopId;
                        cmd.Parameters.Add("@t", SqlDbType.Int).Value = toShopId;
                        cmd.Parameters.Add("@s", SqlDbType.NVarChar, 20).Value = status;
                        cmd.Parameters.Add("@u", SqlDbType.Int).Value = userId;

                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                int newId = Convert.ToInt32(r[0]);
                                HFId.Value = newId.ToString();
                                LblCreated.Text = "Created: " + Convert.ToDateTime(r[1]).ToString("yyyy-MM-dd HH:mm") + " UTC";
                                LblReceived.Text = "Not received";
                            }
                        }
                    }
                    Toast("Saved.");
                }
                else
                {
                    // UPDATE
                    using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.StockTransfer
SET FromShopId=@f, ToShopId=@t, Status=@s
WHERE TransferId=@id;", con))
                    {
                        cmd.Parameters.Add("@f", SqlDbType.Int).Value = fromShopId;
                        cmd.Parameters.Add("@t", SqlDbType.Int).Value = toShopId;
                        cmd.Parameters.Add("@s", SqlDbType.NVarChar, 20).Value = status;
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);
                        cmd.ExecuteNonQuery();
                    }
                    Toast("Updated.");
                }
            }

            // Refresh UI so adding lines works immediately
            LoadGrid(); // refresh the list
            if (!string.IsNullOrEmpty(HFId.Value))
            {
                int id = Convert.ToInt32(HFId.Value);
                LoadHeader(id);  // repopulates dropdowns/status/labels
                LoadLines();     // lines grid for this header
                BtnMarkReceived.Enabled = true;
                ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
            }
        }

        protected void BtnDelete_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(HFId.Value)) { Toast("Select a transfer first."); return; }
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.StockTransfer WHERE TransferId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);
                try { cmd.ExecuteNonQuery(); BtnNew_Click(null, null); Toast("Deleted."); }
                catch (SqlException ex)
                {
                    if (ex.Number == 547) Toast("Can't delete: transfer has lines or is referenced.");
                    else throw;
                }
            }
            LoadGrid();
        }

        protected void BtnMarkReceived_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(HFId.Value)) { Toast("Select a transfer first."); return; }
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("UPDATE dbo.StockTransfer SET Status='RECEIVED', ReceivedAtUtc=SYSUTCDATETIME() WHERE TransferId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);
                cmd.ExecuteNonQuery();
            }
            LoadGrid();
            Toast("Marked as received.");
        }

        // ---- Commands: Lines ----
        protected void BtnNewLine_Click(object sender, EventArgs e)
        {
            HFLineId.Value = string.Empty;
            DdlVariant.SelectedIndex = 0;
            TxtQty.Text = "";
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt3", "M.updateTextFields();", true);
        }

        protected void BtnAddLine_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(HFId.Value)) { Toast("Save header first."); return; }
            if (!Page.IsValid) return;

            int transferId = Convert.ToInt32(HFId.Value);
            int variantId = Convert.ToInt32(DdlVariant.SelectedValue);
            decimal qty = Convert.ToDecimal(TxtQty.Text);

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);

                if (string.IsNullOrEmpty(HFLineId.Value))
                {
                    using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.StockTransferLine (TransferId, VariantId, Qty)
VALUES (@tid, @vid, @q);", con))
                    {
                        cmd.Parameters.Add("@tid", SqlDbType.Int).Value = transferId;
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
UPDATE dbo.StockTransferLine SET VariantId=@vid, Qty=@q WHERE TransferLineId=@id;", con))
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
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.StockTransferLine WHERE TransferLineId=@id;", con))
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

        // ---- Util ----
        private void Toast(string msg)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), Guid.NewGuid().ToString(), "M.toast({html:'" + Server.HtmlEncode(msg) + "'});", true);
        }
        private void HandleSqlException(SqlException ex)
        {
            // No unique key on header besides PK; this is for completeness
            if (ex.Number == 2627 || ex.Number == 2601) Toast("Duplicate not allowed.");
            else throw ex;
        }
    }
}
