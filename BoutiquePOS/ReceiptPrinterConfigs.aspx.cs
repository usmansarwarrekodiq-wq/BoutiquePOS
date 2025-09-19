using System;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Web.UI;
using System.Web.UI.WebControls;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class ReceiptPrinterConfigs : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        { this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None; }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindShops(null);
                BindPresets(null); // build full list + datalist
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
                    DdlShop.Items.Insert(0, new ListItem("-- select --", ""));
                }
            }
        }
        protected void TxtShopFilter_TextChanged(object s, EventArgs e) { BindShops(TxtShopFilter.Text.Trim()); }

        // ===== PRESETS (with filter + datalist) =====
        private DataTable BuildPresetTable()
        {
            // Columns: Label, Name, Width, Cpl
            DataTable t = new DataTable();
            t.Columns.Add("Label", typeof(string));
            t.Columns.Add("Name", typeof(string));
            t.Columns.Add("Width", typeof(int));
            t.Columns.Add("Cpl", typeof(int));

            // Generic ESC/POS
            AddRow(t, "Generic ESC/POS 80mm (48 cpl)", "Generic 80mm", 80, 48);
            AddRow(t, "Generic ESC/POS 58mm (32 cpl)", "Generic 58mm", 58, 32);

            // XPrinter (58mm → ~32 cpl)
            AddRow(t, "XPrinter XP-58IIH (58mm)", "XPrinter XP-58IIH", 58, 32);

            // Rongta, Zonerich, Bixolon, Epson, Star, HPRT (80mm → ~48 cpl)
            AddRow(t, "Rongta RP80 Series (80mm)", "Rongta RP80", 80, 48);
            AddRow(t, "Zonerich AB-80H / 88D (80mm)", "Zonerich AB-80", 80, 48);
            AddRow(t, "Bixolon SRP-350III (80mm)", "Bixolon SRP-350III", 80, 48);
            AddRow(t, "Epson TM-T20III (80mm)", "Epson TM-T20III", 80, 48);
            AddRow(t, "Star mC-Print3 (80mm)", "Star mC-Print3", 80, 48);
            AddRow(t, "HPRT TP808 (80mm)", "HPRT TP808", 80, 48);

            // --- Black Copper (Pakistan) ---
            // 80mm line (use 48 chars/line default)
            AddRow(t, "Black Copper BC-85AC (80mm)", "Black Copper BC-85AC", 80, 48);
            AddRow(t, "Black Copper BC-90AC (80mm)", "Black Copper BC-90AC", 80, 48);
            AddRow(t, "Black Copper BC-98AC (80mm)", "Black Copper BC-98AC", 80, 48);
            AddRow(t, "Black Copper BC-80POS (80mm)", "Black Copper BC-80POS", 80, 48);

            // 58mm line (use 32 chars/line default)
            AddRow(t, "Black Copper BC-58U (58mm)", "Black Copper BC-58U", 58, 32);
            AddRow(t, "Black Copper BC-5890 (58mm)", "Black Copper BC-5890", 58, 32);
            AddRow(t, "Black Copper BC-P58B (58mm)", "Black Copper BC-P58B", 58, 32);

            return t;
        }

        private void AddRow(DataTable t, string label, string name, int width, int cpl)
        {
            DataRow r = t.NewRow();
            r["Label"] = label; r["Name"] = name; r["Width"] = width; r["Cpl"] = cpl;
            t.Rows.Add(r);
        }

        private void BindPresets(string filter)
        {
            DataTable t = BuildPresetTable();
            string q = string.IsNullOrWhiteSpace(filter) ? null : filter.Trim().ToLower();

            DdlPreset.Items.Clear();
            DdlPreset.Items.Add(new ListItem("-- pick a preset --", ""));

            StringBuilder dl = new StringBuilder();
            dl.Append("<datalist id=\"PrinterNameList\">");

            foreach (DataRow r in t.Rows)
            {
                string label = Convert.ToString(r["Label"]);
                string name = Convert.ToString(r["Name"]);
                int width = Convert.ToInt32(r["Width"]);
                int cpl = Convert.ToInt32(r["Cpl"]);

                if (q != null)
                {
                    string hay = (label + " " + name).ToLower();
                    if (hay.IndexOf(q) < 0) continue;
                }

                // dropdown value packs name|width|cpl
                string val = name + "|" + width.ToString() + "|" + cpl.ToString();
                DdlPreset.Items.Add(new ListItem(label, val));

                // add to datalist for typeable printer name
                dl.Append("<option value=\"").Append(Server.HtmlEncode(name)).Append("\"></option>");
            }

            dl.Append("</datalist>");
            LitPrinterNameDatalist.Text = dl.ToString();

            // wire the TextBox to the datalist (HTML5)
            TxtPrinterName.Attributes["list"] = "PrinterNameList";
        }

        protected void TxtPresetFilter_TextChanged(object sender, EventArgs e)
        {
            BindPresets(TxtPresetFilter.Text);
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt_presets", "M.updateTextFields();", true);
        }

        protected void DdlPreset_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplyPresetByValue(DdlPreset.SelectedValue);
        }

        protected void BtnApplyPreset_Click(object sender, EventArgs e)
        {
            ApplyPresetByValue(DdlPreset.SelectedValue);
        }

        private void ApplyPresetByValue(string val)
        {
            if (string.IsNullOrEmpty(val)) { Toast("Select a preset."); return; }
            string[] p = val.Split('|');
            if (p.Length != 3) return;

            TxtPrinterName.Text = p[0];
            TxtPaperWidth.Text = p[1];
            TxtCharsPerLine.Text = p[2];

            Toast("Preset applied. Review values then Save.");
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt3", "M.updateTextFields();", true);
        }

        // --- Grid + CRUD (unchanged from your last working version) ---
        private void LoadGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 800 c.ConfigId, s.Name AS ShopName, c.PrinterName, c.PaperWidthMm, c.CharsPerLine, c.IsDefault, c.CreatedAtUtc
FROM dbo.ReceiptPrinterConfig c
JOIN dbo.Shop s ON s.ShopId=c.ShopId
WHERE (@q IS NULL OR @q='' 
   OR s.Name LIKE '%'+@q+'%' OR ISNULL(c.PrinterName,'') LIKE '%'+@q+'%')
ORDER BY c.ConfigId DESC;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@q", (object)TxtSearch.Text ?? DBNull.Value);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                { DataTable dt = new DataTable(); da.Fill(dt); GV.DataSource = dt; GV.DataBind(); }
            }
        }
        protected void BtnSearch_Click(object s, EventArgs e) { LoadGrid(); }
        protected void GV_PageIndexChanging(object s, GridViewPageEventArgs e) { GV.PageIndex = e.NewPageIndex; LoadGrid(); }

        protected void GV_SelectedIndexChanged(object s, EventArgs e)
        {
            if (GV.SelectedDataKey == null) return;
            int id = Convert.ToInt32(GV.SelectedDataKey.Value);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT ConfigId, ShopId, PrinterName, PaperWidthMm, CharsPerLine, IsDefault, CreatedAtUtc, UpdatedAtUtc
FROM dbo.ReceiptPrinterConfig WHERE ConfigId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HFId.Value = r["ConfigId"].ToString();
                        EnsureShopSelected(Convert.ToInt32(r["ShopId"]));
                        TxtPrinterName.Text = r["PrinterName"] == DBNull.Value ? "" : Convert.ToString(r["PrinterName"]);
                        TxtPaperWidth.Text = Convert.ToInt32(r["PaperWidthMm"]).ToString();
                        TxtCharsPerLine.Text = Convert.ToInt32(r["CharsPerLine"]).ToString();
                        ChkDefault.Checked = Convert.ToBoolean(r["IsDefault"]);
                        LblAudit.Text = "Created: " + Convert.ToDateTime(r["CreatedAtUtc"]).ToString("yyyy-MM-dd HH:mm") + " UTC"
                                      + (r["UpdatedAtUtc"] == DBNull.Value ? "" : " · Updated: " + Convert.ToDateTime(r["UpdatedAtUtc"]).ToString("yyyy-MM-dd HH:mm") + " UTC");
                    }
                }
            }
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }

        protected void BtnNew_Click(object s, EventArgs e)
        {
            HFId.Value = string.Empty;
            if (DdlShop.Items.Count > 0) DdlShop.SelectedIndex = 0;
            TxtPrinterName.Text = ""; TxtPaperWidth.Text = ""; TxtCharsPerLine.Text = ""; ChkDefault.Checked = false; LblAudit.Text = "";
            GV.SelectedIndex = -1;
            TxtPresetFilter.Text = ""; BindPresets(null);
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt2", "M.updateTextFields();", true);
        }

        protected void BtnSave_Click(object s, EventArgs e)
        {
            if (!Page.IsValid) return;
            if (string.IsNullOrEmpty(DdlShop.SelectedValue)) { Toast("Select a shop."); return; }

            int shopId = Convert.ToInt32(DdlShop.SelectedValue);
            string printer = string.IsNullOrWhiteSpace(TxtPrinterName.Text) ? null : TxtPrinterName.Text.Trim();
            int width = Convert.ToInt32(TxtPaperWidth.Text);
            int chars = Convert.ToInt32(TxtCharsPerLine.Text);
            bool isDefault = ChkDefault.Checked;

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);

                if (string.IsNullOrEmpty(HFId.Value))
                {
                    using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.ReceiptPrinterConfig (ShopId, PrinterName, PaperWidthMm, CharsPerLine, IsDefault, CreatedAtUtc, UpdatedAtUtc)
OUTPUT INSERTED.ConfigId, INSERTED.CreatedAtUtc
VALUES (@s, @p, @w, @c, @d, SYSUTCDATETIME(), NULL);", con))
                    {
                        cmd.Parameters.Add("@s", SqlDbType.Int).Value = shopId;
                        cmd.Parameters.Add("@p", SqlDbType.NVarChar, 200).Value = (object)printer ?? DBNull.Value;
                        cmd.Parameters.Add("@w", SqlDbType.Int).Value = width;
                        cmd.Parameters.Add("@c", SqlDbType.Int).Value = chars;
                        cmd.Parameters.Add("@d", SqlDbType.Bit).Value = isDefault ? 1 : 0;

                        try
                        {
                            int newId = 0;
                            using (SqlDataReader r = cmd.ExecuteReader())
                            { if (r.Read()) { newId = Convert.ToInt32(r[0]); LblAudit.Text = "Created: " + Convert.ToDateTime(r[1]).ToString("yyyy-MM-dd HH:mm") + " UTC"; } }
                            HFId.Value = newId.ToString();

                            if (isDefault) { MakeOthersNonDefault(shopId, newId, con); }
                            Toast("Saved.");
                        }
                        catch (SqlException ex)
                        {
                            if (ex.Number == 2627 || ex.Number == 2601) Toast("Config already exists for this shop.");
                            else throw;
                        }
                    }
                }
                else
                {
                    int id = Convert.ToInt32(HFId.Value);
                    using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.ReceiptPrinterConfig
SET ShopId=@s, PrinterName=@p, PaperWidthMm=@w, CharsPerLine=@c, IsDefault=@d, UpdatedAtUtc=SYSUTCDATETIME()
WHERE ConfigId=@id;", con))
                    {
                        cmd.Parameters.Add("@s", SqlDbType.Int).Value = shopId;
                        cmd.Parameters.Add("@p", SqlDbType.NVarChar, 200).Value = (object)printer ?? DBNull.Value;
                        cmd.Parameters.Add("@w", SqlDbType.Int).Value = width;
                        cmd.Parameters.Add("@c", SqlDbType.Int).Value = chars;
                        cmd.Parameters.Add("@d", SqlDbType.Bit).Value = isDefault ? 1 : 0;
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;

                        try { cmd.ExecuteNonQuery(); }
                        catch (SqlException ex)
                        {
                            if (ex.Number == 2627 || ex.Number == 2601) { Toast("Config already exists for this shop."); return; }
                            else throw;
                        }
                    }

                    if (isDefault) { MakeOthersNonDefault(shopId, Convert.ToInt32(HFId.Value), con); }
                    Toast("Updated.");
                }
            }

            LoadGrid();
        }

        protected void BtnDelete_Click(object s, EventArgs e)
        {
            if (string.IsNullOrEmpty(HFId.Value)) { Toast("Select a row first."); return; }
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.ReceiptPrinterConfig WHERE ConfigId=@id;", con))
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
            using (SqlCommand cmd = new SqlCommand("UPDATE dbo.ReceiptPrinterConfig SET IsDefault=0 WHERE ShopId=@s AND ConfigId<>@id;", con))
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
                            DdlShop.Items.Insert(0, new ListItem(Convert.ToString(r["Name"]), Convert.ToInt32(r["ShopId"]).ToString()));
                        }
                    }
                }
            }
            DdlShop.SelectedValue = shopId.ToString();
        }

        private void Toast(string msg)
        { ScriptManager.RegisterStartupScript(this, GetType(), Guid.NewGuid().ToString(), "M.toast({html:'" + Server.HtmlEncode(msg) + "'});", true); }
    }
}
