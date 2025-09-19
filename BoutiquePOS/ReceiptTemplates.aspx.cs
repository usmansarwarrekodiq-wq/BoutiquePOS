using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class ReceiptTemplates : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        { this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None; }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindShops(null);
                LoadGrid();
            }
        }

        // --- Shops dropdown with filter ---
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
        protected void TxtShopFilter_TextChanged(object s, EventArgs e) { BindShops(TxtShopFilter.Text.Trim()); }

        // --- Grid ---
        private void LoadGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 800 t.ReceiptTemplateId, s.Name AS ShopName, t.Name, t.IsDefault, t.HeaderName, t.Phone, t.CreatedAtUtc
FROM dbo.ReceiptTemplate t
JOIN dbo.Shop s ON s.ShopId=t.ShopId
WHERE (@q IS NULL OR @q='' 
   OR s.Name LIKE '%'+@q+'%' OR t.Name LIKE '%'+@q+'%' OR t.HeaderName LIKE '%'+@q+'%' OR ISNULL(t.Phone,'') LIKE '%'+@q+'%')
ORDER BY t.ReceiptTemplateId DESC;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@q", (object)TxtSearch.Text ?? DBNull.Value);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                { DataTable dt = new DataTable(); da.Fill(dt); GV.DataSource = dt; GV.DataBind(); }
            }
        }
        protected void BtnSearch_Click(object s, EventArgs e) { LoadGrid(); }
        protected void GV_PageIndexChanging(object s, System.Web.UI.WebControls.GridViewPageEventArgs e) { GV.PageIndex = e.NewPageIndex; LoadGrid(); }

        protected void GV_SelectedIndexChanged(object s, EventArgs e)
        {
            if (GV.SelectedDataKey == null) return;
            int id = Convert.ToInt32(GV.SelectedDataKey.Value);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT ReceiptTemplateId, ShopId, Name, TemplateHtml, IsDefault, HeaderName, AddressLine1, AddressLine2,
       Phone, TaxRegNo, FooterText, ThanksText, LogoUrl, CreatedAtUtc, UpdatedAtUtc
FROM dbo.ReceiptTemplate WHERE ReceiptTemplateId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HFId.Value = r["ReceiptTemplateId"].ToString();
                        EnsureShopSelected(Convert.ToInt32(r["ShopId"]));
                        TxtName.Text = Convert.ToString(r["Name"]);
                        TxtTemplateHtml.Text = Convert.ToString(r["TemplateHtml"]);
                        ChkIsDefault.Checked = Convert.ToBoolean(r["IsDefault"]);
                        TxtHeaderName.Text = Convert.ToString(r["HeaderName"]);
                        TxtAddr1.Text = r["AddressLine1"] == DBNull.Value ? "" : Convert.ToString(r["AddressLine1"]);
                        TxtAddr2.Text = r["AddressLine2"] == DBNull.Value ? "" : Convert.ToString(r["AddressLine2"]);
                        TxtPhone.Text = r["Phone"] == DBNull.Value ? "" : Convert.ToString(r["Phone"]);
                        TxtTaxReg.Text = r["TaxRegNo"] == DBNull.Value ? "" : Convert.ToString(r["TaxRegNo"]);
                        TxtFooter.Text = r["FooterText"] == DBNull.Value ? "" : Convert.ToString(r["FooterText"]);
                        TxtThanks.Text = r["ThanksText"] == DBNull.Value ? "" : Convert.ToString(r["ThanksText"]);
                        LblAudit.Text = "Created: " + Convert.ToDateTime(r["CreatedAtUtc"]).ToString("yyyy-MM-dd HH:mm") + " UTC"
                                      + (r["UpdatedAtUtc"] == DBNull.Value ? "" : " · Updated: " + Convert.ToDateTime(r["UpdatedAtUtc"]).ToString("yyyy-MM-dd HH:mm") + " UTC");
                    }
                }
            }
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }

        // --- CRUD ---
        protected void BtnNew_Click(object s, EventArgs e)
        {
            HFId.Value = string.Empty;
            if (DdlShop.Items.Count > 0) DdlShop.SelectedIndex = 0;
            TxtName.Text = ""; TxtTemplateHtml.Text = ""; ChkIsDefault.Checked = false;
            TxtHeaderName.Text = ""; TxtAddr1.Text = ""; TxtAddr2.Text = ""; TxtPhone.Text = ""; TxtTaxReg.Text = "";
            TxtFooter.Text = ""; TxtThanks.Text = ""; LblAudit.Text = ""; ChkClearLogo.Checked = false;
            GV.SelectedIndex = -1;
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt2", "M.updateTextFields();", true);
        }

        protected void BtnSave_Click(object s, EventArgs e)
        {
            if (!Page.IsValid) return;
            if (string.IsNullOrEmpty(DdlShop.SelectedValue)) { Toast("Select a shop."); return; }

            int shopId = Convert.ToInt32(DdlShop.SelectedValue);
            string name = TxtName.Text.Trim();
            bool isDefault = ChkIsDefault.Checked;
            string html = TxtTemplateHtml.Text;
            string header = TxtHeaderName.Text.Trim();
            string addr1 = string.IsNullOrWhiteSpace(TxtAddr1.Text) ? null : TxtAddr1.Text.Trim();
            string addr2 = string.IsNullOrWhiteSpace(TxtAddr2.Text) ? null : TxtAddr2.Text.Trim();
            string phone = string.IsNullOrWhiteSpace(TxtPhone.Text) ? null : TxtPhone.Text.Trim();
            string tax = string.IsNullOrWhiteSpace(TxtTaxReg.Text) ? null : TxtTaxReg.Text.Trim();
            string footer = string.IsNullOrWhiteSpace(TxtFooter.Text) ? null : TxtFooter.Text.Trim();
            string thanks = string.IsNullOrWhiteSpace(TxtThanks.Text) ? null : TxtThanks.Text.Trim();

            byte[] logoBytes = null; string logoCt = null;
            if (FULogo.HasFile)
            {
                logoBytes = FULogo.FileBytes;
                logoCt = FULogo.PostedFile.ContentType;
            }

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);

                if (string.IsNullOrEmpty(HFId.Value))
                {
                    using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.ReceiptTemplate
(ShopId, Name, TemplateHtml, IsDefault, HeaderName, AddressLine1, AddressLine2, Phone, TaxRegNo, FooterText, ThanksText, LogoUrl, CreatedAtUtc, UpdatedAtUtc, LogoImage, LogoContentType)
OUTPUT INSERTED.ReceiptTemplateId, INSERTED.CreatedAtUtc
VALUES
(@s, @n, @h, @d, @hn, @a1, @a2, @p, @tax, @f, @thx, NULL, SYSUTCDATETIME(), NULL, @logo, @ct);", con))
                    {
                        cmd.Parameters.Add("@s", SqlDbType.Int).Value = shopId;
                        cmd.Parameters.Add("@n", SqlDbType.NVarChar, 120).Value = name;
                        cmd.Parameters.Add("@h", SqlDbType.NVarChar).Value = html;
                        cmd.Parameters.Add("@d", SqlDbType.Bit).Value = isDefault ? 1 : 0;
                        cmd.Parameters.Add("@hn", SqlDbType.NVarChar, 120).Value = header;
                        cmd.Parameters.Add("@a1", SqlDbType.NVarChar, 200).Value = (object)addr1 ?? DBNull.Value;
                        cmd.Parameters.Add("@a2", SqlDbType.NVarChar, 200).Value = (object)addr2 ?? DBNull.Value;
                        cmd.Parameters.Add("@p", SqlDbType.NVarChar, 50).Value = (object)phone ?? DBNull.Value;
                        cmd.Parameters.Add("@tax", SqlDbType.NVarChar, 60).Value = (object)tax ?? DBNull.Value;
                        cmd.Parameters.Add("@f", SqlDbType.NVarChar, 300).Value = (object)footer ?? DBNull.Value;
                        cmd.Parameters.Add("@thx", SqlDbType.NVarChar, 120).Value = (object)thanks ?? DBNull.Value;
                        cmd.Parameters.Add("@logo", SqlDbType.VarBinary).Value = (object)logoBytes ?? DBNull.Value;
                        cmd.Parameters.Add("@ct", SqlDbType.NVarChar, 100).Value = (object)logoCt ?? DBNull.Value;

                        try
                        {
                            int newId = 0;
                            using (SqlDataReader r = cmd.ExecuteReader())
                            { if (r.Read()) { newId = Convert.ToInt32(r[0]); LblAudit.Text = "Created: " + Convert.ToDateTime(r[1]).ToString("yyyy-MM-dd HH:mm") + " UTC"; } }
                            HFId.Value = newId.ToString();

                            if (isDefault) { MakeOthersNonDefault(shopId, newId, con); }
                            Toast("Saved.");
                        }
                        catch (SqlException ex) { HandleSqlException(ex); }
                    }
                }
                else
                {
                    int id = Convert.ToInt32(HFId.Value);

                    // base update
                    using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.ReceiptTemplate
SET ShopId=@s, Name=@n, TemplateHtml=@h, IsDefault=@d, HeaderName=@hn, AddressLine1=@a1, AddressLine2=@a2,
    Phone=@p, TaxRegNo=@tax, FooterText=@f, ThanksText=@thx, UpdatedAtUtc=SYSUTCDATETIME()
WHERE ReceiptTemplateId=@id;", con))
                    {
                        cmd.Parameters.Add("@s", SqlDbType.Int).Value = shopId;
                        cmd.Parameters.Add("@n", SqlDbType.NVarChar, 120).Value = name;
                        cmd.Parameters.Add("@h", SqlDbType.NVarChar).Value = html;
                        cmd.Parameters.Add("@d", SqlDbType.Bit).Value = isDefault ? 1 : 0;
                        cmd.Parameters.Add("@hn", SqlDbType.NVarChar, 120).Value = header;
                        cmd.Parameters.Add("@a1", SqlDbType.NVarChar, 200).Value = (object)addr1 ?? DBNull.Value;
                        cmd.Parameters.Add("@a2", SqlDbType.NVarChar, 200).Value = (object)addr2 ?? DBNull.Value;
                        cmd.Parameters.Add("@p", SqlDbType.NVarChar, 50).Value = (object)phone ?? DBNull.Value;
                        cmd.Parameters.Add("@tax", SqlDbType.NVarChar, 60).Value = (object)tax ?? DBNull.Value;
                        cmd.Parameters.Add("@f", SqlDbType.NVarChar, 300).Value = (object)footer ?? DBNull.Value;
                        cmd.Parameters.Add("@thx", SqlDbType.NVarChar, 120).Value = (object)thanks ?? DBNull.Value;
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                        try { cmd.ExecuteNonQuery(); }
                        catch (SqlException ex) { HandleSqlException(ex); return; }
                    }

                    // optional logo ops
                    if (ChkClearLogo.Checked)
                    {
                        using (SqlCommand cmd = new SqlCommand("UPDATE dbo.ReceiptTemplate SET LogoImage=NULL, LogoContentType=NULL WHERE ReceiptTemplateId=@id;", con))
                        { cmd.Parameters.Add("@id", SqlDbType.Int).Value = id; cmd.ExecuteNonQuery(); }
                    }
                    else if (logoBytes != null)
                    {
                        using (SqlCommand cmd = new SqlCommand("UPDATE dbo.ReceiptTemplate SET LogoImage=@b, LogoContentType=@ct WHERE ReceiptTemplateId=@id;", con))
                        {
                            cmd.Parameters.Add("@b", SqlDbType.VarBinary).Value = logoBytes;
                            cmd.Parameters.Add("@ct", SqlDbType.NVarChar, 100).Value = (object)logoCt ?? DBNull.Value;
                            cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                            cmd.ExecuteNonQuery();
                        }
                    }

                    if (isDefault) { MakeOthersNonDefault(shopId, id, con); }
                    Toast("Updated.");
                }
            }

            LoadGrid();
        }

        protected void BtnDelete_Click(object s, EventArgs e)
        {
            if (string.IsNullOrEmpty(HFId.Value)) { Toast("Select a row first."); return; }
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.ReceiptTemplate WHERE ReceiptTemplateId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);
                try { cmd.ExecuteNonQuery(); BtnNew_Click(null, null); Toast("Deleted."); }
                catch (SqlException ex)
                {
                    if (ex.Number == 547) Toast("Can't delete: referenced by another record.");
                    else throw;
                }
            }
            LoadGrid();
        }

        // --- Helpers ---
        private void MakeOthersNonDefault(int shopId, int keepId, SqlConnection con)
        {
            using (SqlCommand cmd = new SqlCommand("UPDATE dbo.ReceiptTemplate SET IsDefault=0 WHERE ShopId=@s AND ReceiptTemplateId<>@id;", con))
            { cmd.Parameters.Add("@s", SqlDbType.Int).Value = shopId; cmd.Parameters.Add("@id", SqlDbType.Int).Value = keepId; cmd.ExecuteNonQuery(); }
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
                            DdlShop.Items.Insert(0, new System.Web.UI.WebControls.ListItem(Convert.ToString(r["Name"]), Convert.ToInt32(r["ShopId"]).ToString()));
                        }
                    }
                }
            }
            DdlShop.SelectedValue = shopId.ToString();
        }

        private void Toast(string msg)
        { ScriptManager.RegisterStartupScript(this, GetType(), Guid.NewGuid().ToString(), "M.toast({html:'" + Server.HtmlEncode(msg) + "'});", true); }

        private void HandleSqlException(SqlException ex)
        {
            // Unique index: (ShopId, Name)
            if (ex.Number == 2627 || ex.Number == 2601) Toast("Duplicate name for this shop.");
            else throw ex;
        }
    }
}
