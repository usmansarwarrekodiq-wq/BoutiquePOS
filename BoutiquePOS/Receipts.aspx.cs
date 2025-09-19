using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class Receipts : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindSales(null);
                DdlChannel.SelectedValue = "EMAIL";
                DdlFormat.SelectedValue = "HTML";
                LoadGrid();
            }
        }

        // ---------- Dropdown binding with type-to-filter ----------
        private void BindSales(string filter)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 300 s.SaleId,
       s.DocNo +
         ISNULL(' — ' + LTRIM(RTRIM(ISNULL(c.FirstName,''))) + 
                CASE WHEN ISNULL(c.LastName,'')<>'' THEN ' ' + c.LastName ELSE '' END,'') +
         ISNULL(' · ' + c.Phone,'') AS Label
FROM dbo.Sale s
LEFT JOIN dbo.Customer c ON c.CustomerId=s.CustomerId
WHERE (@q IS NULL OR @q='' 
       OR s.DocNo LIKE '%'+@q+'%' 
       OR ISNULL(c.FirstName,'') LIKE '%'+@q+'%' 
       OR ISNULL(c.LastName,'') LIKE '%'+@q+'%'
       OR ISNULL(c.Phone,'') LIKE '%'+@q+'%'
       OR ISNULL(c.Email,'') LIKE '%'+@q+'%')
ORDER BY s.SaleId DESC;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@q", (object)(string.IsNullOrWhiteSpace(filter) ? null : filter) ?? DBNull.Value);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable(); da.Fill(dt);
                    DdlSale.DataSource = dt; DdlSale.DataTextField = "Label"; DdlSale.DataValueField = "SaleId"; DdlSale.DataBind();
                    DdlSale.Items.Insert(0, new System.Web.UI.WebControls.ListItem("-- select --", ""));
                }
            }
        }

        protected void TxtSaleFilter_TextChanged(object sender, EventArgs e)
        {
            BindSales(TxtSaleFilter.Text.Trim());
        }

        // ---------- Auto-fill hooks ----------
        protected void DdlSale_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(DdlSale.SelectedValue)) return;

            if (ChkUseCustomer.Checked) FillSentToFromCustomer();
            if (ChkAutoPayload.Checked) GeneratePayload();

            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt_sale", "M.updateTextFields();", true);
        }

        protected void DdlChannel_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ChkUseCustomer.Checked && !string.IsNullOrEmpty(DdlSale.SelectedValue))
                FillSentToFromCustomer();

            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt_channel", "M.updateTextFields();", true);
        }

        protected void DdlFormat_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ChkAutoPayload.Checked && !string.IsNullOrEmpty(DdlSale.SelectedValue))
                GeneratePayload();

            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt_format", "M.updateTextFields();", true);
        }

        protected void BtnRegen_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(DdlSale.SelectedValue)) { Toast("Select a sale first."); return; }
            GeneratePayload();
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt_regen", "M.updateTextFields();", true);
        }

        // ---------- Grid ----------
        private void LoadGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 800 r.ReceiptId, s.DocNo, r.Channel, r.PayloadFormat, r.SentTo, r.CreatedAtUtc
FROM dbo.Receipt r
JOIN dbo.Sale s ON s.SaleId = r.SaleId
WHERE (@q IS NULL OR @q='' 
       OR s.DocNo LIKE '%'+@q+'%' 
       OR r.Channel LIKE '%'+@q+'%' 
       OR ISNULL(r.SentTo,'') LIKE '%'+@q+'%')
ORDER BY r.ReceiptId DESC;", con))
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
        protected void GV_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        { GV.PageIndex = e.NewPageIndex; LoadGrid(); }

        protected void GV_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (GV.SelectedDataKey == null) return;
            int id = Convert.ToInt32(GV.SelectedDataKey.Value);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT ReceiptId, SaleId, Channel, PayloadFormat, Payload, SentTo, CreatedAtUtc
FROM dbo.Receipt WHERE ReceiptId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HFId.Value = r["ReceiptId"].ToString();
                        EnsureSaleSelected(Convert.ToInt32(r["SaleId"]));
                        DdlChannel.SelectedValue = Convert.ToString(r["Channel"]);
                        DdlFormat.SelectedValue = Convert.ToString(r["PayloadFormat"]);
                        TxtPayload.Text = Convert.ToString(r["Payload"]);
                        TxtSentTo.Text = r["SentTo"] == DBNull.Value ? "" : Convert.ToString(r["SentTo"]);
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
            if (DdlSale.Items.Count > 0) DdlSale.SelectedIndex = 0;
            DdlChannel.SelectedValue = "EMAIL";
            DdlFormat.SelectedValue = "HTML";
            TxtPayload.Text = "";
            TxtSentTo.Text = "";
            LblCreated.Text = "";
            GV.SelectedIndex = -1;
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt2", "M.updateTextFields();", true);
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            if (string.IsNullOrEmpty(DdlSale.SelectedValue)) { Toast("Select a sale."); return; }

            int saleId = Convert.ToInt32(DdlSale.SelectedValue);
            string channel = DdlChannel.SelectedValue;
            string format = DdlFormat.SelectedValue;
            string payload = TxtPayload.Text.Trim();
            string sentTo = string.IsNullOrWhiteSpace(TxtSentTo.Text) ? null : TxtSentTo.Text.Trim();

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);

                if (string.IsNullOrEmpty(HFId.Value))
                {
                    using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.Receipt (SaleId, Channel, PayloadFormat, Payload, SentTo, CreatedAtUtc)
OUTPUT INSERTED.ReceiptId, INSERTED.CreatedAtUtc
VALUES (@s, @c, @f, @p, @to, SYSUTCDATETIME());", con))
                    {
                        cmd.Parameters.Add("@s", SqlDbType.Int).Value = saleId;
                        cmd.Parameters.Add("@c", SqlDbType.NVarChar, 20).Value = channel;
                        cmd.Parameters.Add("@f", SqlDbType.NVarChar, 20).Value = format;
                        cmd.Parameters.Add("@p", SqlDbType.NVarChar).Value = payload;
                        cmd.Parameters.Add("@to", SqlDbType.NVarChar, 120).Value = (object)sentTo ?? DBNull.Value;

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
UPDATE dbo.Receipt
SET SaleId=@s, Channel=@c, PayloadFormat=@f, Payload=@p, SentTo=@to
WHERE ReceiptId=@id;", con))
                    {
                        cmd.Parameters.Add("@s", SqlDbType.Int).Value = saleId;
                        cmd.Parameters.Add("@c", SqlDbType.NVarChar, 20).Value = channel;
                        cmd.Parameters.Add("@f", SqlDbType.NVarChar, 20).Value = format;
                        cmd.Parameters.Add("@p", SqlDbType.NVarChar).Value = payload;
                        cmd.Parameters.Add("@to", SqlDbType.NVarChar, 120).Value = (object)sentTo ?? DBNull.Value;
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);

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
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Receipt WHERE ReceiptId=@id;", con))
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

        // ---------- Auto helpers ----------
        private void FillSentToFromCustomer()
        {
            if (string.IsNullOrEmpty(DdlSale.SelectedValue)) return;
            int saleId = Convert.ToInt32(DdlSale.SelectedValue);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 1 c.Email, c.Phone
FROM dbo.Sale s
LEFT JOIN dbo.Customer c ON c.CustomerId = s.CustomerId
WHERE s.SaleId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = saleId;
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    string email = null; string phone = null;
                    if (r.Read())
                    {
                        email = r["Email"] == DBNull.Value ? null : Convert.ToString(r["Email"]);
                        phone = r["Phone"] == DBNull.Value ? null : Convert.ToString(r["Phone"]);
                    }

                    string channel = DdlChannel.SelectedValue;
                    string pick = null;
                    if (channel == "EMAIL" && !string.IsNullOrEmpty(email)) pick = email;
                    else if (channel == "SMS" && !string.IsNullOrEmpty(phone)) pick = phone;

                    if (!string.IsNullOrEmpty(pick))
                    {
                        TxtSentTo.Text = pick;
                    }
                    else
                    {
                        // don't overwrite if we can't find a match
                        Toast("Customer has no " + (channel == "EMAIL" ? "email" : "phone") + " on file.");
                    }
                }
            }
        }

        private void GeneratePayload()
        {
            if (string.IsNullOrEmpty(DdlSale.SelectedValue)) return;

            int saleId = Convert.ToInt32(DdlSale.SelectedValue);
            string docNo = GetSaleDocNo(saleId);
            string format = DdlFormat.SelectedValue;

            string payload;
            string utcNow = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm") + " UTC";

            if (format == "TEXT")
            {
                payload =
                    "SALE " + docNo + "\r\n" +
                    "Printed: " + utcNow + "\r\n" +
                    "Thanks for your purchase!";
            }
            else if (format == "JSON")
            {
                // very small JSON for transport systems
                payload =
                    "{\r\n" +
                    "  \"docNo\": \"" + Safe(docNo) + "\",\r\n" +
                    "  \"printedAtUtc\": \"" + Safe(utcNow) + "\",\r\n" +
                    "  \"message\": \"Thanks for your purchase!\"\r\n" +
                    "}";
            }
            else // HTML default
            {
                payload =
                    "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Receipt " + Safe(docNo) + "</title></head>" +
                    "<body style=\"font-family:Arial,Helvetica,sans-serif;font-size:13px;\">" +
                    "<h3 style=\"margin:0 0 8px;\">Receipt " + Safe(docNo) + "</h3>" +
                    "<div style=\"color:#555;margin-bottom:12px;\">Printed: " + Safe(utcNow) + "</div>" +
                    "<p>Thanks for your purchase!</p>" +
                    "</body></html>";
            }

            TxtPayload.Text = payload;
        }

        private string GetSaleDocNo(int saleId)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT DocNo FROM dbo.Sale WHERE SaleId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = saleId;
                object o = cmd.ExecuteScalar();
                return o == null || o == DBNull.Value ? ("#" + saleId.ToString()) : Convert.ToString(o);
            }
        }

        private static string Safe(string s)
        {
            return s == null ? "" : s.Replace("\"", "&quot;");
        }

        // ---------- Utilities ----------
        private void EnsureSaleSelected(int saleId)
        {
            if (DdlSale.Items.FindByValue(saleId.ToString()) == null)
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 1 s.SaleId,
       s.DocNo +
         ISNULL(' — ' + LTRIM(RTRIM(ISNULL(c.FirstName,''))) + 
                CASE WHEN ISNULL(c.LastName,'')<>'' THEN ' ' + c.LastName ELSE '' END,'') +
         ISNULL(' · ' + c.Phone,'') AS Label
FROM dbo.Sale s
LEFT JOIN dbo.Customer c ON c.CustomerId=s.CustomerId
WHERE s.SaleId=@id;", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = saleId;
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            DdlSale.Items.Insert(0,
                                new System.Web.UI.WebControls.ListItem(
                                    Convert.ToString(r["Label"]),
                                    Convert.ToInt32(r["SaleId"]).ToString()));
                        }
                    }
                }
            }
            DdlSale.SelectedValue = saleId.ToString();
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
