using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Web.UI;
using System.Web.UI.WebControls;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class Promotions : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        { this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None; }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindShops(null);
                BuildTypeDatalist();
                BuildCouponDatalist();
                BuildSkuDatalist(); // for payload presets (Buy/Get SKU autocomplete)
                LoadGrid();
            }
        }

        // ---------- Shops dropdown with filter ----------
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
                    DdlShop.Items.Insert(0, new ListItem("-- none --", ""));
                }
            }
        }
        protected void TxtShopFilter_TextChanged(object sender, EventArgs e) { BindShops(TxtShopFilter.Text.Trim()); }

        // ---------- Datalists ----------
        private void BuildTypeDatalist()
        {
            string html = "<datalist id=\"PromoTypeList\">" +
                          "<option value=\"PERCENT_OFF\"></option>" +
                          "<option value=\"AMOUNT_OFF\"></option>" +
                          "<option value=\"BUY_X_GET_Y\"></option>" +
                          "<option value=\"FREE_GIFT\"></option>" +
                          "<option value=\"PRICE_OVERRIDE\"></option>" +
                          "</datalist>";
            LitTypeDatalist.Text = html;
            TxtType.Attributes["list"] = "PromoTypeList";
        }

        private void BuildCouponDatalist()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT DISTINCT CouponCode FROM dbo.Promotion
WHERE CouponCode IS NOT NULL AND LTRIM(RTRIM(CouponCode))<>'' 
ORDER BY CouponCode;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    StringBuilder sb = new StringBuilder();
                    sb.Append("<datalist id=\"CouponList\">");
                    while (r.Read())
                    {
                        string code = Convert.ToString(r["CouponCode"]);
                        sb.Append("<option value=\"").Append(Server.HtmlEncode(code)).Append("\"></option>");
                    }
                    sb.Append("</datalist>");
                    LitCouponDatalist.Text = sb.ToString();
                    TxtCoupon.Attributes["list"] = "CouponList";
                }
            }
        }

        private void BuildSkuDatalist()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 1000 SKU, Name
FROM dbo.Product
WHERE IsActive=1
ORDER BY Name;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    StringBuilder sb = new StringBuilder();
                    sb.Append("<datalist id=\"SkuList\">");
                    while (r.Read())
                    {
                        string sku = Convert.ToString(r["SKU"]);
                        string name = Convert.ToString(r["Name"]);
                        sb.Append("<option value=\"").Append(Server.HtmlEncode(sku)).Append("\">")
                          .Append(Server.HtmlEncode(name)).Append("</option>");
                    }
                    sb.Append("</datalist>");
                    LitSkuDatalist.Text = sb.ToString();
                    TxtBuySku.Attributes["list"] = "SkuList";
                    TxtGetSku.Attributes["list"] = "SkuList";
                }
            }
        }

        // ---------- Grid ----------
        private void LoadGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 800 p.PromotionId, s.Name AS ShopName, p.Name, p.[Type], p.CouponCode, p.IsStackable, p.IsActive,
       p.StartsAtUtc, p.EndsAtUtc
FROM dbo.Promotion p
LEFT JOIN dbo.Shop s ON s.ShopId = p.ShopId
WHERE (@q IS NULL OR @q='' 
   OR p.Name LIKE '%'+@q+'%' 
   OR ISNULL(p.CouponCode,'') LIKE '%'+@q+'%'
   OR ISNULL(s.Name,'') LIKE '%'+@q+'%')
ORDER BY p.PromotionId DESC;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@q", (object)TxtSearch.Text ?? DBNull.Value);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable(); da.Fill(dt);
                    GV.DataSource = dt; GV.DataBind();
                }
            }
        }
        protected void BtnSearch_Click(object sender, EventArgs e) { LoadGrid(); }
        protected void GV_PageIndexChanging(object sender, GridViewPageEventArgs e) { GV.PageIndex = e.NewPageIndex; LoadGrid(); }

        protected void GV_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (GV.SelectedDataKey == null) return;
            int id = Convert.ToInt32(GV.SelectedDataKey.Value);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT PromotionId, ShopId, Name, [Type], StartsAtUtc, EndsAtUtc, IsStackable, CouponCode, MinSubtotal, PayloadJson, IsActive
FROM dbo.Promotion WHERE PromotionId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HFId.Value = r["PromotionId"].ToString();
                        object sid = r["ShopId"];
                        if (sid != DBNull.Value) EnsureShopSelected(Convert.ToInt32(sid));
                        else if (DdlShop.Items.FindByValue("") != null) DdlShop.SelectedValue = "";

                        TxtName.Text = Convert.ToString(r["Name"]);
                        TxtType.Text = Convert.ToString(r["Type"]);
                        TxtStarts.Text = r["StartsAtUtc"] == DBNull.Value ? "" : Convert.ToDateTime(r["StartsAtUtc"]).ToString("yyyy-MM-dd");
                        TxtEnds.Text = r["EndsAtUtc"] == DBNull.Value ? "" : Convert.ToDateTime(r["EndsAtUtc"]).ToString("yyyy-MM-dd");
                        ChkStack.Checked = Convert.ToBoolean(r["IsStackable"]);
                        TxtCoupon.Text = r["CouponCode"] == DBNull.Value ? "" : Convert.ToString(r["CouponCode"]);
                        TxtMinSubtotal.Text = r["MinSubtotal"] == DBNull.Value ? "" : Convert.ToDecimal(r["MinSubtotal"]).ToString("0.####", CultureInfo.InvariantCulture);
                        TxtPayload.Text = r["PayloadJson"] == DBNull.Value ? "" : Convert.ToString(r["PayloadJson"]);
                        ChkActive.Checked = Convert.ToBoolean(r["IsActive"]);
                    }
                }
            }

            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }

        // ---------- CRUD ----------
        protected void BtnNew_Click(object sender, EventArgs e)
        {
            HFId.Value = string.Empty;
            if (DdlShop.Items.Count > 0) DdlShop.SelectedIndex = 0; // "-- none --"
            TxtName.Text = ""; TxtType.Text = "";
            TxtStarts.Text = ""; TxtEnds.Text = "";
            ChkStack.Checked = false; TxtCoupon.Text = ""; TxtMinSubtotal.Text = ""; TxtPayload.Text = ""; ChkActive.Checked = true;
            DdlDatePreset.SelectedIndex = 0; DdlPayloadPreset.SelectedIndex = 0;
            TogglePresetPanels(null);
            GV.SelectedIndex = -1;
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt2", "M.updateTextFields();", true);
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            int? shopId = string.IsNullOrEmpty(DdlShop.SelectedValue) ? (int?)null : Convert.ToInt32(DdlShop.SelectedValue);
            string name = TxtName.Text.Trim();
            string type = TxtType.Text.Trim();

            // Dates: we accept yyyy-MM-dd; interpret as 00:00 for start and 23:59 for end (UTC)
            DateTime? starts = ParseUtcDateOnlyStart(TxtStarts.Text);
            DateTime? ends = ParseUtcDateOnlyEnd(TxtEnds.Text);

            bool stack = ChkStack.Checked;
            string coupon = string.IsNullOrWhiteSpace(TxtCoupon.Text) ? null : TxtCoupon.Text.Trim();
            decimal? minSub = ParseDecimal(TxtMinSubtotal.Text);
            string payload = string.IsNullOrWhiteSpace(TxtPayload.Text) ? null : TxtPayload.Text.Trim();
            bool active = ChkActive.Checked;

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);

                if (string.IsNullOrEmpty(HFId.Value))
                {
                    using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.Promotion (Name, [Type], ShopId, StartsAtUtc, EndsAtUtc, IsStackable, CouponCode, MinSubtotal, PayloadJson, IsActive)
OUTPUT INSERTED.PromotionId
VALUES (@n, @t, @s, @st, @en, @stack, @c, @min, @p, @a);", con))
                    {
                        cmd.Parameters.Add("@n", SqlDbType.NVarChar, 120).Value = name;
                        cmd.Parameters.Add("@t", SqlDbType.NVarChar, 30).Value = type;
                        cmd.Parameters.Add("@s", SqlDbType.Int).Value = (object)shopId ?? DBNull.Value;
                        cmd.Parameters.Add("@st", SqlDbType.DateTime2, 3).Value = (object)starts ?? DBNull.Value;
                        cmd.Parameters.Add("@en", SqlDbType.DateTime2, 3).Value = (object)ends ?? DBNull.Value;
                        cmd.Parameters.Add("@stack", SqlDbType.Bit).Value = stack ? 1 : 0;
                        cmd.Parameters.Add("@c", SqlDbType.NVarChar, 40).Value = (object)coupon ?? DBNull.Value;
                        cmd.Parameters.Add("@min", SqlDbType.Decimal).Value = (object)minSub ?? DBNull.Value;
                        cmd.Parameters.Add("@p", SqlDbType.NVarChar, 2000).Value = (object)payload ?? DBNull.Value;
                        cmd.Parameters.Add("@a", SqlDbType.Bit).Value = active ? 1 : 0;

                        try
                        {
                            object newIdObj = cmd.ExecuteScalar();
                            if (newIdObj != null && newIdObj != DBNull.Value) HFId.Value = Convert.ToInt32(newIdObj).ToString();
                            Toast("Saved.");
                        }
                        catch (SqlException ex) { HandleSqlException(ex); }
                    }
                }
                else
                {
                    using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.Promotion
SET Name=@n, [Type]=@t, ShopId=@s, StartsAtUtc=@st, EndsAtUtc=@en, IsStackable=@stack,
    CouponCode=@c, MinSubtotal=@min, PayloadJson=@p, IsActive=@a
WHERE PromotionId=@id;", con))
                    {
                        cmd.Parameters.Add("@n", SqlDbType.NVarChar, 120).Value = name;
                        cmd.Parameters.Add("@t", SqlDbType.NVarChar, 30).Value = type;
                        cmd.Parameters.Add("@s", SqlDbType.Int).Value = (object)shopId ?? DBNull.Value;
                        cmd.Parameters.Add("@st", SqlDbType.DateTime2, 3).Value = (object)starts ?? DBNull.Value;
                        cmd.Parameters.Add("@en", SqlDbType.DateTime2, 3).Value = (object)ends ?? DBNull.Value;
                        cmd.Parameters.Add("@stack", SqlDbType.Bit).Value = stack ? 1 : 0;
                        cmd.Parameters.Add("@c", SqlDbType.NVarChar, 40).Value = (object)coupon ?? DBNull.Value;
                        cmd.Parameters.Add("@min", SqlDbType.Decimal).Value = (object)minSub ?? DBNull.Value;
                        cmd.Parameters.Add("@p", SqlDbType.NVarChar, 2000).Value = (object)payload ?? DBNull.Value;
                        cmd.Parameters.Add("@a", SqlDbType.Bit).Value = active ? 1 : 0;
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);

                        try { cmd.ExecuteNonQuery(); Toast("Updated."); }
                        catch (SqlException ex) { HandleSqlException(ex); }
                    }
                }
            }

            BuildCouponDatalist(); // refresh suggestions if a new code was added
            LoadGrid();
        }

        protected void BtnDelete_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(HFId.Value)) { Toast("Select a row first."); return; }
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Promotion WHERE PromotionId=@id;", con))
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

        // ---------- Date presets ----------
        protected void DdlDatePreset_SelectedIndexChanged(object sender, EventArgs e)
        {
            // No-op here; user clicks Apply to commit changes (keeps UX predictable with UpdatePanel)
        }

        protected void BtnApplyDatePreset_Click(object sender, EventArgs e)
        {
            string v = DdlDatePreset.SelectedValue;
            if (string.IsNullOrEmpty(v)) { Toast("Pick a range preset."); return; }

            DateTime utcNow = DateTime.UtcNow;
            DateTime startUtc, endUtc;

            if (v == "TODAY")
            {
                startUtc = new DateTime(utcNow.Year, utcNow.Month, utcNow.Day, 0, 0, 0, DateTimeKind.Utc);
                endUtc = startUtc.AddDays(1).AddMinutes(-1);
            }
            else if (v == "NEXT7")
            {
                startUtc = new DateTime(utcNow.Year, utcNow.Month, utcNow.Day, 0, 0, 0, DateTimeKind.Utc);
                endUtc = startUtc.AddDays(7).AddMinutes(-1);
            }
            else if (v == "MONTH")
            {
                startUtc = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                endUtc = startUtc.AddMonths(1).AddMinutes(-1);
            }
            else /* NEXT30 */
            {
                startUtc = new DateTime(utcNow.Year, utcNow.Month, utcNow.Day, 0, 0, 0, DateTimeKind.Utc);
                endUtc = startUtc.AddDays(30).AddMinutes(-1);
            }

            TxtStarts.Text = startUtc.ToString("yyyy-MM-dd");
            TxtEnds.Text = endUtc.ToString("yyyy-MM-dd");
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt_dates", "M.updateTextFields();", true);
            Toast("Date preset applied. Review then Save.");
        }

        // ---------- Payload presets ----------
        protected void DdlPayloadPreset_SelectedIndexChanged(object sender, EventArgs e)
        {
            TogglePresetPanels(DdlPayloadPreset.SelectedValue);
        }

        protected void BtnApplyPayload_Click(object sender, EventArgs e)
        {
            string kind = DdlPayloadPreset.SelectedValue;
            if (string.IsNullOrEmpty(kind)) { Toast("Pick a payload preset."); return; }

            string json;
            if (kind == "PERCENT_OFF")
            {
                decimal pct = ParseDecimal(TxtPct.Text) ?? 0m;
                decimal? max = ParseDecimal(TxtMaxDisc.Text);
                json = max.HasValue
                    ? "{\"kind\":\"PERCENT_OFF\",\"percent\":" + pct.ToString("0.##", CultureInfo.InvariantCulture) + ",\"maxDiscount\":" + max.Value.ToString("0.####", CultureInfo.InvariantCulture) + "}"
                    : "{\"kind\":\"PERCENT_OFF\",\"percent\":" + pct.ToString("0.##", CultureInfo.InvariantCulture) + "}";
            }
            else if (kind == "AMOUNT_OFF")
            {
                decimal amt = ParseDecimal(TxtAmt.Text) ?? 0m;
                json = "{\"kind\":\"AMOUNT_OFF\",\"amount\":" + amt.ToString("0.####", CultureInfo.InvariantCulture) + "}";
            }
            else /* BUY_X_GET_Y */
            {
                string buySku = string.IsNullOrWhiteSpace(TxtBuySku.Text) ? "" : TxtBuySku.Text.Trim();
                decimal buyQty = ParseDecimal(TxtBuyQty.Text) ?? 0m;
                string getSku = string.IsNullOrWhiteSpace(TxtGetSku.Text) ? "" : TxtGetSku.Text.Trim();
                decimal getQty = ParseDecimal(TxtGetQty.Text) ?? 0m;
                decimal? getPct = ParseDecimal(TxtGetPct.Text);

                StringBuilder sb = new StringBuilder();
                sb.Append("{\"kind\":\"BUY_X_GET_Y\",\"buy\":{\"sku\":\"").Append(JsonEscape(buySku)).Append("\",\"qty\":")
                  .Append(buyQty.ToString("0.####", CultureInfo.InvariantCulture)).Append("},")
                  .Append("\"get\":{\"sku\":\"").Append(JsonEscape(getSku)).Append("\",\"qty\":")
                  .Append(getQty.ToString("0.####", CultureInfo.InvariantCulture)).Append("}");
                if (getPct.HasValue)
                    sb.Append(",\"getPercent\":").Append(getPct.Value.ToString("0.##", CultureInfo.InvariantCulture));
                sb.Append("}");
                json = sb.ToString();
            }

            TxtPayload.Text = json;
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt_payload", "M.updateTextFields();", true);
            Toast("Payload preset applied. Review JSON then Save.");
        }

        private void TogglePresetPanels(string kind)
        {
            pnlPercent.Visible = (kind == "PERCENT_OFF");
            pnlAmount.Visible = (kind == "AMOUNT_OFF");
            pnlBxGy.Visible = (kind == "BUY_X_GET_Y");
        }

        // ---------- Helpers ----------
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

        private DateTime? ParseUtcDateOnlyStart(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            DateTime d;
            if (DateTime.TryParseExact(s.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out d))
                return new DateTime(d.Year, d.Month, d.Day, 0, 0, 0, DateTimeKind.Utc);
            return ParseUtc(s); // fallback to previous parser
        }

        private DateTime? ParseUtcDateOnlyEnd(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            DateTime d;
            if (DateTime.TryParseExact(s.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out d))
                return new DateTime(d.Year, d.Month, d.Day, 23, 59, 0, DateTimeKind.Utc);
            return ParseUtc(s); // fallback
        }

        private DateTime? ParseUtc(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            DateTime dt;
            if (DateTime.TryParseExact(s.Trim(), new string[] { "yyyy-MM-dd HH:mm", "yyyy-MM-dd" },
                CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out dt))
                return dt;
            if (DateTime.TryParse(s.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out dt))
                return dt;
            Toast("Invalid date/time. Use calendar or yyyy-MM-dd.");
            return null;
        }

        private decimal? ParseDecimal(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            decimal d;
            if (decimal.TryParse(s.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out d))
                return d;
            Toast("Invalid number format.");
            return null;
        }

        private string JsonEscape(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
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
