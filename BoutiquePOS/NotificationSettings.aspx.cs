using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Web.Script.Serialization;
using System.Web.UI;
using BoutiquePOS.Data; // Db.GetConnection(), Db.EnsureOpen(con)

namespace BoutiquePOS
{
    public partial class NotificationSettings : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            // Classic WebForms validators (no unobtrusive)
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindShops();
                BindGrid();
                BindPresets(); // initial
                MUpdateTextFields();
            }
        }

        private void BindShops()
        {
            ddlShop.Items.Clear();
            ddlShop.Items.Add(new System.Web.UI.WebControls.ListItem("-- Select Shop --", ""));
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT ShopId, Name FROM dbo.Shop WHERE IsActive=1 ORDER BY Name;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        ddlShop.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(r["Name"]), Convert.ToString(r["ShopId"])
                        ));
                    }
                }
            }
        }

        private string Channel()
        {
            string ch = (txtChannel.Text ?? "").Trim();
            return ch.ToUpperInvariant();
        }

        private void BindPresets()
        {
            string ch = Channel();

            ddlPreset.Items.Clear();
            ddlPreset.Items.Add(new System.Web.UI.WebControls.ListItem("-- Select Preset --", ""));

            if (ch == "EMAIL")
            {
                ddlPreset.Items.Add(new System.Web.UI.WebControls.ListItem("SMTP (Basic)", "EMAIL_SMTP_BASIC"));
                ddlPreset.Items.Add(new System.Web.UI.WebControls.ListItem("SMTP (Gmail App Password)", "EMAIL_SMTP_GMAIL"));
                ddlPreset.Items.Add(new System.Web.UI.WebControls.ListItem("SMTP (Office 365)", "EMAIL_SMTP_O365"));
            }
            else if (ch == "SMS")
            {
                ddlPreset.Items.Add(new System.Web.UI.WebControls.ListItem("Twilio (Recommended)", "SMS_TWILIO"));
            }
            else if (ch == "SLACK")
            {
                ddlPreset.Items.Add(new System.Web.UI.WebControls.ListItem("Incoming Webhook", "SLACK_WEBHOOK"));
            }
            else if (ch == "WEBHOOK")
            {
                ddlPreset.Items.Add(new System.Web.UI.WebControls.ListItem("Generic POST (JSON)", "WEBHOOK_POST_JSON"));
                ddlPreset.Items.Add(new System.Web.UI.WebControls.ListItem("Generic POST (Form)", "WEBHOOK_POST_FORM"));
            }
            else
            {
                ddlPreset.Items.Add(new System.Web.UI.WebControls.ListItem("Generic POST (JSON)", "WEBHOOK_POST_JSON"));
            }
        }

        protected void txtChannel_TextChanged(object sender, EventArgs e)
        {
            BindPresets();
            Toast("Channel updated. Presets reloaded.");
            MUpdateTextFields();
        }

        protected void ddlPreset_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(ddlPreset.SelectedValue))
                return;

            string ch = Channel();
            string key = ddlPreset.SelectedValue;

            if (string.IsNullOrEmpty(ch))
            {
                if (key.StartsWith("EMAIL")) txtChannel.Text = "EMAIL";
                else if (key.StartsWith("SMS")) txtChannel.Text = "SMS";
                else if (key.StartsWith("SLACK")) txtChannel.Text = "SLACK";
                else txtChannel.Text = "WEBHOOK";
                ch = Channel();
            }

            string json = GetPresetJson(ch, key);
            if (!string.IsNullOrEmpty(json))
            {
                txtConfig.Text = json;
                lblMsg.Text = "Preset applied. Replace placeholders (REPLACE_ME, URLs, keys).";
                Toast("Preset applied.");
            }
            else
            {
                lblMsg.Text = "No preset available for this selection.";
            }

            MUpdateTextFields();
        }

        private string GetPresetJson(string channel, string key)
        {
            if (key == "EMAIL_SMTP_BASIC")
            {
                return
@"{
  ""provider"": ""smtp"",
  ""host"": ""smtp.example.com"",
  ""port"": 587,
  ""username"": ""apikey"",
  ""password"": ""REPLACE_ME"",
  ""fromAddress"": ""no-reply@example.com"",
  ""fromName"": ""Your Shop"",
  ""useSsl"": true,
  ""timeoutSeconds"": 30
}";
            }
            if (key == "EMAIL_SMTP_GMAIL")
            {
                return
@"{
  ""provider"": ""smtp"",
  ""host"": ""smtp.gmail.com"",
  ""port"": 587,
  ""username"": ""your@gmail.com"",
  ""password"": ""APP_PASSWORD"",
  ""fromAddress"": ""your@gmail.com"",
  ""fromName"": ""Your Shop"",
  ""useSsl"": true
}";
            }
            if (key == "EMAIL_SMTP_O365")
            {
                return
@"{
  ""provider"": ""smtp"",
  ""host"": ""smtp.office365.com"",
  ""port"": 587,
  ""username"": ""user@domain.com"",
  ""password"": ""REPLACE_ME"",
  ""fromAddress"": ""user@domain.com"",
  ""fromName"": ""Your Shop"",
  ""useSsl"": true
}";
            }
            if (key == "SMS_TWILIO")
            {
                return
@"{
  ""provider"": ""twilio"",
  ""accountSid"": ""ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"",
  ""authToken"": ""REPLACE_ME"",
  ""from"": ""+15551234567"",
  ""messagingServiceSid"": null
}";
            }
            if (key == "SLACK_WEBHOOK")
            {
                return
@"{
  ""webhookUrl"": ""https://hooks.slack.com/services/XXX/YYY/ZZZ"",
  ""channel"": ""#pos-alerts"",
  ""username"": ""POS Bot"",
  ""iconEmoji"": "":bell:"",
  ""mention"": ""@here""
}";
            }
            if (key == "WEBHOOK_POST_JSON")
            {
                return
@"{
  ""url"": ""https://example.com/webhook"",
  ""method"": ""POST"",
  ""headers"": {
    ""Authorization"": ""Bearer REPLACE_ME"",
    ""Content-Type"": ""application/json""
  },
  ""bodyTemplate"": {
    ""event"": ""{{Event}}"",
    ""shopId"": ""{{ShopId}}"",
    ""payload"": {{PayloadJson}}
  },
  ""timeoutSeconds"": 10,
  ""verifySsl"": true
}";
            }
            if (key == "WEBHOOK_POST_FORM")
            {
                return
@"{
  ""url"": ""https://example.com/webhook"",
  ""method"": ""POST"",
  ""headers"": {
    ""Content-Type"": ""application/x-www-form-urlencoded""
  },
  ""form"": {
    ""event"": ""{{Event}}"",
    ""shopId"": ""{{ShopId}}"",
    ""data"": ""{{PayloadBase64}}""
  },
  ""timeoutSeconds"": 10,
  ""verifySsl"": true
}";
            }
            return null;
        }

        private void BindGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT ns.NotificationSettingId, s.Name AS ShopName, ns.Channel, ns.IsEnabled
FROM dbo.NotificationSetting ns
JOIN dbo.Shop s ON s.ShopId = ns.ShopId
WHERE (@q IS NULL OR @q='' OR s.Name LIKE @like OR ns.Channel LIKE @like)
ORDER BY ns.NotificationSettingId DESC;", con))
            {
                string q = txtSearch.Text != null ? txtSearch.Text.Trim() : "";
                cmd.Parameters.AddWithValue("@q", (object)q ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@like", "%" + (q ?? "") + "%");

                Db.EnsureOpen(con);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    gv.DataSource = dt;
                    gv.DataBind();
                }
            }
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            BindGrid();
        }

        protected void gv_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            gv.PageIndex = e.NewPageIndex;
            BindGrid();
        }

        protected void gv_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (gv.SelectedDataKey == null) return;
            int id = Convert.ToInt32(gv.SelectedDataKey.Value);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT NotificationSettingId, ShopId, Channel, IsEnabled, ConfigJson
FROM dbo.NotificationSetting
WHERE NotificationSettingId=@Id;", con))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        hfId.Value = Convert.ToString(r["NotificationSettingId"]);
                        string shopId = Convert.ToString(r["ShopId"]);
                        if (ddlShop.Items.FindByValue(shopId) != null) ddlShop.SelectedValue = shopId;

                        txtChannel.Text = Convert.ToString(r["Channel"]);
                        chkEnabled.Checked = Convert.ToBoolean(r["IsEnabled"]);
                        txtConfig.Text = r["ConfigJson"] == DBNull.Value ? "" : Convert.ToString(r["ConfigJson"]);
                        lblMsg.Text = "";
                    }
                }
            }
            BindPresets();
            Toast("Loaded for edit.");
            MUpdateTextFields();
        }

        protected void btnNew_Click(object sender, EventArgs e)
        {
            ClearForm();
            BindPresets();
            Toast("Ready for a new setting.");
            MUpdateTextFields();
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            int id = 0;
            int.TryParse(hfId.Value, out id);

            if (string.IsNullOrEmpty(ddlShop.SelectedValue))
            {
                lblMsg.Text = "Shop is required.";
                return;
            }

            int shopId = Convert.ToInt32(ddlShop.SelectedValue);
            string channel = Channel();
            bool enabled = chkEnabled.Checked;
            string cfg = (txtConfig.Text ?? "").Trim();

            if (cfg.Length > 0 && !IsValidJson(cfg))
            {
                lblMsg.Text = "ConfigJson must be valid JSON.";
                return;
            }

            if (id == 0)
                InsertSetting(shopId, channel, enabled, cfg);
            else
                UpdateSetting(id, shopId, channel, enabled, cfg);

            BindGrid();
            MUpdateTextFields();
        }

        protected void btnDelete_Click(object sender, EventArgs e)
        {
            int id = 0;
            int.TryParse(hfId.Value, out id);
            if (id == 0)
            {
                lblMsg.Text = "Nothing to delete.";
                return;
            }

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.NotificationSetting WHERE NotificationSettingId=@Id;", con))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }
                Toast("Deleted.");
                ClearForm();
                BindGrid();
                BindPresets();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547)
                {
                    lblMsg.Text = "Cannot delete this record.";
                    return;
                }
                throw;
            }
        }

        // ===== Test Send =====

        protected void btnTest_Click(object sender, EventArgs e)
        {
            string channel = Channel();
            string cfg = (txtConfig.Text ?? "").Trim();
            string target = (txtTestTarget.Text ?? "").Trim();
            string message = (txtTestMessage.Text ?? "").Trim();
            if (message.Length == 0) message = "This is a POS test.";

            if (string.IsNullOrEmpty(channel))
            {
                lblMsg.Text = "Set Channel before testing.";
                return;
            }
            if (cfg.Length == 0 || !IsValidJson(cfg))
            {
                lblMsg.Text = "Enter a valid ConfigJson before testing.";
                return;
            }

            try
            {
                JavaScriptSerializer js = new JavaScriptSerializer();
                dynamic obj = js.DeserializeObject(cfg);

                if (channel == "EMAIL")
                {
                    if (target.Length == 0)
                    {
                        lblMsg.Text = "Enter Test Target (email).";
                        return;
                    }
                    TestEmail(obj, target, message);
                }
                else if (channel == "SMS")
                {
                    if (target.Length == 0)
                    {
                        lblMsg.Text = "Enter Test Target (+E164 phone).";
                        return;
                    }
                    TestSmsTwilio(obj, target, message);
                }
                else if (channel == "SLACK")
                {
                    TestSlack(obj, message);
                }
                else // WEBHOOK or others
                {
                    TestWebhook(obj, message);
                }

                Toast("Test sent. Check destination.");
                lblMsg.Text = "Test sent. If not received, check credentials and spam/junk.";
            }
            catch (WebException ex)
            {
                string msg = ExtractWebException(ex);
                lblMsg.Text = "Test failed: " + msg;
            }
            catch (SmtpException ex)
            {
                lblMsg.Text = "SMTP error: " + ex.Message;
            }
            catch (Exception ex)
            {
                lblMsg.Text = "Test failed: " + ex.Message;
            }
        }

        private void TestEmail(dynamic cfg, string to, string message)
        {
            string host = GetStr(cfg, "host");
            int port = GetInt(cfg, "port", 587);
            string user = GetStr(cfg, "username");
            string pass = GetStr(cfg, "password");
            string from = GetStr(cfg, "fromAddress");
            string fromName = GetStr(cfg, "fromName");
            bool useSsl = GetBool(cfg, "useSsl", true);
            int timeoutSec = GetInt(cfg, "timeoutSeconds", 30);

            using (SmtpClient smtp = new SmtpClient(host, port))
            {
                smtp.EnableSsl = useSsl;
                smtp.Credentials = new NetworkCredential(user, pass);
                smtp.Timeout = timeoutSec * 1000;

                MailMessage mail = new MailMessage();
                mail.From = new MailAddress(from, fromName);
                mail.To.Add(new MailAddress(to));
                mail.Subject = "POS Test Notification";
                mail.Body = message;

                smtp.Send(mail);
            }
        }

        private void TestSmsTwilio(dynamic cfg, string to, string message)
        {
            string sid = GetStr(cfg, "accountSid");
            string token = GetStr(cfg, "authToken");
            string from = GetStr(cfg, "from");
            string msid = GetStr(cfg, "messagingServiceSid"); // optional

            string url = "https://api.twilio.com/2010-04-01/Accounts/" + sid + "/Messages.json";
            string body = "To=" + Uri.EscapeDataString(to) +
                          "&Body=" + Uri.EscapeDataString(message);

            if (!string.IsNullOrEmpty(msid))
                body += "&MessagingServiceSid=" + Uri.EscapeDataString(msid);
            else
                body += "&From=" + Uri.EscapeDataString(from);

            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST";
            string auth = Convert.ToBase64String(Encoding.ASCII.GetBytes(sid + ":" + token));
            req.Headers[HttpRequestHeader.Authorization] = "Basic " + auth;
            req.ContentType = "application/x-www-form-urlencoded";

            byte[] data = Encoding.UTF8.GetBytes(body);
            using (Stream s = req.GetRequestStream()) { s.Write(data, 0, data.Length); }

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            {
                // success if 2xx
            }
        }

        private void TestSlack(dynamic cfg, string message)
        {
            string webhook = GetStr(cfg, "webhookUrl");
            string channel = GetStr(cfg, "channel");
            string username = GetStr(cfg, "username");
            string iconEmoji = GetStr(cfg, "iconEmoji");
            string mention = GetStr(cfg, "mention");

            string text = (mention != null && mention.Length > 0) ? mention + " " + message : message;

            string payload = "{"
                + "\"text\":\"" + JsonEscape(text) + "\""
                + (channel != null && channel.Length > 0 ? ",\"channel\":\"" + JsonEscape(channel) + "\"" : "")
                + (username != null && username.Length > 0 ? ",\"username\":\"" + JsonEscape(username) + "\"" : "")
                + (iconEmoji != null && iconEmoji.Length > 0 ? ",\"icon_emoji\":\"" + JsonEscape(iconEmoji) + "\"" : "")
                + "}";

            PostJson(webhook, payload, 15, true, null);
        }

        private void TestWebhook(dynamic cfg, string message)
        {
            string url = GetStr(cfg, "url");
            string method = GetStr(cfg, "method");
            if (string.IsNullOrEmpty(method)) method = "POST";
            int timeout = GetInt(cfg, "timeoutSeconds", 10);
            bool verify = GetBool(cfg, "verifySsl", true);

            // headers
            dynamic headers = GetObj(cfg, "headers");

            // JSON body template OR form
            dynamic bodyTemplate = GetObj(cfg, "bodyTemplate");
            dynamic form = GetObj(cfg, "form");

            string shopId = ddlShop.SelectedValue;

            // Build payloads
            string payloadJson = "{\"message\":\"" + JsonEscape(message) + "\",\"time\":\"" + JsonEscape(DateTime.UtcNow.ToString("o")) + "\"}";
            string payloadBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(payloadJson));

            if (bodyTemplate != null)
            {
                string raw = new JavaScriptSerializer().Serialize(bodyTemplate);
                raw = raw.Replace("{{Event}}", "Test")
                         .Replace("{{ShopId}}", shopId)
                         .Replace("{{PayloadJson}}", payloadJson);
                PostJson(url, raw, timeout, verify, headers);
                return;
            }

            if (form != null)
            {
                // Serialize form and substitute
                string formJson = new JavaScriptSerializer().Serialize(form);
                formJson = formJson.Replace("{{Event}}", "Test")
                                   .Replace("{{ShopId}}", shopId)
                                   .Replace("{{PayloadBase64}}", payloadBase64);

                // Turn it into key=value pairs
                dynamic formObj = new JavaScriptSerializer().DeserializeObject(formJson);
                StringBuilder sb = new StringBuilder();
                foreach (System.Collections.DictionaryEntry kv in (System.Collections.IDictionary)formObj)
                {
                    if (sb.Length > 0) sb.Append("&");
                    sb.Append(Uri.EscapeDataString(Convert.ToString(kv.Key)));
                    sb.Append("=");
                    sb.Append(Uri.EscapeDataString(Convert.ToString(kv.Value)));
                }
                PostForm(url, sb.ToString(), timeout, verify, headers);

                return;
            }

            // default: send minimal JSON
            string minimal = "{\"event\":\"Test\",\"message\":\"" + JsonEscape(message) + "\"}";
            PostJson(url, minimal, timeout, verify, headers);
        }

        // === Helpers ===

        private bool IsValidJson(string s)
        {
            try { new JavaScriptSerializer().DeserializeObject(s); return true; }
            catch { return false; }
        }

        private string GetStr(dynamic obj, string key)
        {
            try
            {
                object v = ((System.Collections.IDictionary)obj)[key];
                return v == null ? null : Convert.ToString(v);
            }
            catch { return null; }
        }
        private int GetInt(dynamic obj, string key, int defVal)
        {
            try
            {
                object v = ((System.Collections.IDictionary)obj)[key];
                if (v == null) return defVal;
                int n;
                if (int.TryParse(Convert.ToString(v), out n)) return n;
                return defVal;
            }
            catch { return defVal; }
        }
        private bool GetBool(dynamic obj, string key, bool defVal)
        {
            try
            {
                object v = ((System.Collections.IDictionary)obj)[key];
                if (v == null) return defVal;
                bool b;
                if (bool.TryParse(Convert.ToString(v), out b)) return b;
                int i;
                if (int.TryParse(Convert.ToString(v), out i)) return i != 0;
                return defVal;
            }
            catch { return defVal; }
        }
        private dynamic GetObj(dynamic obj, string key)
        {
            try { return ((System.Collections.IDictionary)obj)[key]; } catch { return null; }
        }

        private string JsonEscape(string s)
        {
            if (s == null) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n");
        }

        private void PostJson(string url, string json, int timeoutSeconds, bool verifySsl, dynamic headers)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST";
            req.ContentType = "application/json";
            req.Timeout = timeoutSeconds * 1000;

            // Optional headers
            if (headers != null)
            {
                foreach (System.Collections.DictionaryEntry kv in (System.Collections.IDictionary)headers)
                {
                    string k = Convert.ToString(kv.Key);
                    string v = Convert.ToString(kv.Value);
                    if (k.Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
                        req.ContentType = v;
                    else
                        req.Headers[k] = v;
                }
            }

            byte[] data = Encoding.UTF8.GetBytes(json);
            using (Stream s = req.GetRequestStream()) { s.Write(data, 0, data.Length); }

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            {
                // success if 2xx
            }
        }

        private void PostForm(string url, string formBody, int timeoutSeconds, bool verifySsl, dynamic headers)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST";
            req.ContentType = "application/x-www-form-urlencoded";
            req.Timeout = timeoutSeconds * 1000;

            if (headers != null)
            {
                foreach (System.Collections.DictionaryEntry kv in (System.Collections.IDictionary)headers)
                {
                    string k = Convert.ToString(kv.Key);
                    string v = Convert.ToString(kv.Value);
                    if (k.Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
                        req.ContentType = v;
                    else
                        req.Headers[k] = v;
                }
            }

            byte[] data = Encoding.UTF8.GetBytes(formBody);
            using (Stream s = req.GetRequestStream()) { s.Write(data, 0, data.Length); }

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            {
                // success if 2xx
            }
        }

        private string ExtractWebException(WebException ex)
        {
            try
            {
                if (ex.Response != null)
                {
                    using (var sr = new StreamReader(ex.Response.GetResponseStream()))
                    {
                        return ex.Message + " — " + sr.ReadToEnd();
                    }
                }
            }
            catch { }
            return ex.Message;
        }

        private void InsertSetting(int shopId, string channel, bool enabled, string cfg)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.NotificationSetting (ShopId, Channel, IsEnabled, ConfigJson)
VALUES (@ShopId, @Channel, @IsEnabled, @ConfigJson);", con))
                {
                    cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId;
                    cmd.Parameters.Add("@Channel", SqlDbType.NVarChar, 20).Value = channel;
                    cmd.Parameters.Add("@IsEnabled", SqlDbType.Bit).Value = enabled ? 1 : 0;
                    if (cfg.Length > 0)
                        cmd.Parameters.Add("@ConfigJson", SqlDbType.NVarChar, 2000).Value = cfg;
                    else
                        cmd.Parameters.Add("@ConfigJson", SqlDbType.NVarChar, 2000).Value = DBNull.Value;

                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }
                Toast("Setting created.");
                ClearForm();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    lblMsg.Text = "Duplicate Shop + Channel. Pick a different Channel.";
                    return;
                }
                throw;
            }
        }

        private void UpdateSetting(int id, int shopId, string channel, bool enabled, string cfg)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.NotificationSetting
SET ShopId=@ShopId, Channel=@Channel, IsEnabled=@IsEnabled, ConfigJson=@ConfigJson
WHERE NotificationSettingId=@Id;", con))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId;
                    cmd.Parameters.Add("@Channel", SqlDbType.NVarChar, 20).Value = channel;
                    cmd.Parameters.Add("@IsEnabled", SqlDbType.Bit).Value = enabled ? 1 : 0;
                    if (cfg.Length > 0)
                        cmd.Parameters.Add("@ConfigJson", SqlDbType.NVarChar, 2000).Value = cfg;
                    else
                        cmd.Parameters.Add("@ConfigJson", SqlDbType.NVarChar, 2000).Value = DBNull.Value;

                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }
                Toast("Setting updated.");
                ClearForm();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    lblMsg.Text = "Duplicate Shop + Channel. Pick a different Channel.";
                    return;
                }
                throw;
            }
        }

        private void ClearForm()
        {
            hfId.Value = "0";
            if (ddlShop.Items.Count > 0) ddlShop.SelectedIndex = 0;
            txtChannel.Text = "";
            chkEnabled.Checked = false;
            txtConfig.Text = "";
            txtTestTarget.Text = "";
            txtTestMessage.Text = "";
            lblMsg.Text = "";
        }

        private void MUpdateTextFields()
        {
            string js = @"
try{
  if(window.M && M.updateTextFields){ M.updateTextFields(); }
  if(window.M && M.FormSelect){
    var elems = document.querySelectorAll('select');
    M.FormSelect.init(elems);
  }
}catch(_){ }";
            ScriptManager.RegisterStartupScript(this, GetType(), "mInit" + DateTime.UtcNow.Ticks, js, true);
        }

        private void Toast(string message)
        {
            string safe = (message ?? "").Replace("\\", "\\\\").Replace("'", "\\'");
            string js = "try{M&&M.toast&&M.toast({html:'" + safe + "'});}catch(_){ }";
            ScriptManager.RegisterStartupScript(this, GetType(), "toast" + DateTime.UtcNow.Ticks, js, true);
        }
    }
}
