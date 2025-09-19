using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class GiftCards : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                ChkActive.Checked = true;
                LoadGrid();
                // initial customer grid empty
                BindCustomerGrid(string.Empty);
            }
        }

        /* -------------------- Gift Card grid / form -------------------- */

        private void LoadGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 500 GiftCardId, Code, InitialAmount, Balance, ExpiresAtUtc, IsActive
FROM dbo.GiftCard
WHERE (@q IS NULL OR @q='' OR Code LIKE '%' + @q + '%')
ORDER BY GiftCardId DESC;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@q", (object)TxtSearch.Text ?? DBNull.Value);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    GV.DataSource = dt;
                    GV.DataBind();
                }
            }
        }

        protected void GV_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            GV.PageIndex = e.NewPageIndex; LoadGrid();
        }

        protected void GV_SelectedIndexChanged(object sender, EventArgs e)
        {
            int id = Convert.ToInt32(GV.SelectedDataKey.Value);
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT GiftCardId, Code, InitialAmount, Balance, ExpiresAtUtc, IssuedToCustomerId, IsActive
FROM dbo.GiftCard WHERE GiftCardId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HFId.Value = r["GiftCardId"].ToString();
                        TxtCode.Text = Convert.ToString(r["Code"]);
                        TxtInitial.Text = Convert.ToDecimal(r["InitialAmount"]).ToString("0.####");
                        TxtBalance.Text = Convert.ToDecimal(r["Balance"]).ToString("0.####");
                        object exp = r["ExpiresAtUtc"];
                        if (exp == DBNull.Value)
                        {
                            TxtExpDate.Text = string.Empty;
                            TxtExpTime.Text = string.Empty;
                        }
                        else
                        {
                            DateTime epo = Convert.ToDateTime(exp);
                            TxtExpDate.Text = epo.ToString("yyyy-MM-dd");
                            TxtExpTime.Text = epo.ToString("HH:mm");
                        }




                        object cid = r["IssuedToCustomerId"];
                        TxtCustomerId.Text = cid == DBNull.Value ? "" : Convert.ToInt32(cid).ToString();
                        ChkActive.Checked = Convert.ToBoolean(r["IsActive"]);
                    }
                }
            }
            // if there is a customer, load their details to labels
            int cId;
            if (int.TryParse(TxtCustomerId.Text, out cId))
                LoadCustomerMini(cId);
            else
                ClearCustomerMini();

            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }

        protected void BtnSearch_Click(object sender, EventArgs e) { LoadGrid(); }

        protected void BtnNew_Click(object sender, EventArgs e)
        {
            HFId.Value = string.Empty;
            TxtCode.Text = string.Empty;
            TxtInitial.Text = string.Empty;
            TxtBalance.Text = string.Empty;
            TxtExpDate.Text = string.Empty;
            TxtExpTime.Text = string.Empty;

            TxtCustomerId.Text = string.Empty;
            ChkActive.Checked = true;
            ClearCustomerMini();
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }
        private static DateTime? GetExpiryUtcFromPickers(string dateStr, string timeStr)
        {
            if (string.IsNullOrWhiteSpace(dateStr))
                return null;

            DateTime dateOnly;
            if (!DateTime.TryParseExact(dateStr.Trim(), "yyyy-MM-dd", null,
                System.Globalization.DateTimeStyles.None, out dateOnly))
                return null;

            int hh = 23, mm = 59, ss = 59; // end-of-day default
            if (!string.IsNullOrWhiteSpace(timeStr))
            {
                DateTime t;
                if (DateTime.TryParseExact(timeStr.Trim(), "HH:mm", null,
                    System.Globalization.DateTimeStyles.None, out t))
                {
                    hh = t.Hour; mm = t.Minute; ss = 0;
                }
            }

            var dt = new DateTime(
                dateOnly.Year, dateOnly.Month, dateOnly.Day,
                hh, mm, ss, DateTimeKind.Utc // treat picker values as UTC directly
            );
            return dt;
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            string code = TxtCode.Text.Trim();
            decimal initial = DecimalParse(TxtInitial.Text);
            decimal balance = DecimalParse(TxtBalance.Text);
            DateTime? exp = GetExpiryUtcFromPickers(TxtExpDate.Text, TxtExpTime.Text);

            int? custId = ParseNullableInt(TxtCustomerId.Text);
            bool active = ChkActive.Checked;

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);

                if (string.IsNullOrEmpty(HFId.Value))
                {
                    using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.GiftCard (Code, InitialAmount, Balance, ExpiresAtUtc, IssuedToCustomerId, IsActive)
VALUES (@c,@i,@b,@e,@cid,@a);", con))
                    {
                        cmd.Parameters.Add("@c", SqlDbType.NVarChar, 40).Value = code;
                        cmd.Parameters.Add("@i", SqlDbType.Decimal).Value = initial;
                        cmd.Parameters.Add("@b", SqlDbType.Decimal).Value = balance;
                        cmd.Parameters.Add("@e", SqlDbType.DateTime2).Value = (object)exp ?? DBNull.Value;
                        cmd.Parameters.Add("@cid", SqlDbType.Int).Value = (object)custId ?? DBNull.Value;
                        cmd.Parameters.Add("@a", SqlDbType.Bit).Value = active;
                        try { cmd.ExecuteNonQuery(); Toast("Saved."); }
                        catch (SqlException ex) { HandleSqlException(ex); }
                    }
                }
                else
                {
                    using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.GiftCard SET Code=@c, InitialAmount=@i, Balance=@b, ExpiresAtUtc=@e, IssuedToCustomerId=@cid, IsActive=@a
WHERE GiftCardId=@id;", con))
                    {
                        cmd.Parameters.Add("@c", SqlDbType.NVarChar, 40).Value = code;
                        cmd.Parameters.Add("@i", SqlDbType.Decimal).Value = initial;
                        cmd.Parameters.Add("@b", SqlDbType.Decimal).Value = balance;
                        cmd.Parameters.Add("@e", SqlDbType.DateTime2).Value = (object)exp ?? DBNull.Value;
                        cmd.Parameters.Add("@cid", SqlDbType.Int).Value = (object)custId ?? DBNull.Value;
                        cmd.Parameters.Add("@a", SqlDbType.Bit).Value = active;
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
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.GiftCard WHERE GiftCardId=@id", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);
                try { cmd.ExecuteNonQuery(); BtnNew_Click(null, null); Toast("Deleted."); }
                catch (SqlException ex)
                {
                    if (ex.Number == 547) Toast("Can't delete: in use by other records (payments/txns).");
                    else throw;
                }
            }
            LoadGrid();
        }

        /* -------------------- Customer search / autofill -------------------- */

        protected void BtnCustSearch_Click(object sender, EventArgs e)
        {
            string q = (TxtCustSearch.Text ?? string.Empty).Trim();
            BindCustomerGrid(q);
        }

        private void BindCustomerGrid(string q)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 50 CustomerId, FirstName, LastName, Email, Phone
FROM dbo.Customer
WHERE (@q = '') OR
      (FirstName LIKE '%'+@q+'%' OR LastName LIKE '%'+@q+'%' OR Email LIKE '%'+@q+'%' OR Phone LIKE '%'+@q+'%')
ORDER BY CustomerId DESC;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@q", SqlDbType.NVarChar, 120).Value = q ?? string.Empty;
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    GVCust.DataSource = dt;
                    GVCust.DataBind();
                }
            }
        }

        protected void GVCust_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            GVCust.PageIndex = e.NewPageIndex;
            BindCustomerGrid((TxtCustSearch.Text ?? string.Empty).Trim());
        }

        protected void GVCust_SelectedIndexChanged(object sender, EventArgs e)
        {
            int custId = Convert.ToInt32(GVCust.SelectedDataKey.Value);
            TxtCustomerId.Text = custId.ToString();
            LoadCustomerMini(custId);
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt2", "M.updateTextFields();", true);
        }

        protected void BtnLoadCustomer_Click(object sender, EventArgs e)
        {
            int cid;
            if (!int.TryParse(TxtCustomerId.Text, out cid)) { Toast("Enter a valid CustomerId."); return; }
            LoadCustomerMini(cid);
        }

        protected void BtnClearCustomer_Click(object sender, EventArgs e)
        {
            TxtCustomerId.Text = string.Empty;
            ClearCustomerMini();
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt3", "M.updateTextFields();", true);
        }

        private void LoadCustomerMini(int customerId)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 1 FirstName, LastName, Email, Phone
FROM dbo.Customer WHERE CustomerId=@id;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = customerId;
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        string name = Convert.ToString(r["FirstName"]) + " " + Convert.ToString(r["LastName"]);
                        LblCustName.Text = name.Trim();
                        LblCustEmail.Text = Convert.ToString(r["Email"]);
                        LblCustPhone.Text = Convert.ToString(r["Phone"]);
                    }
                    else
                    {
                        ClearCustomerMini();
                        Toast("Customer not found.");
                    }
                }
            }
        }

        private void ClearCustomerMini()
        {
            LblCustName.Text = "-";
            LblCustEmail.Text = "-";
            LblCustPhone.Text = "-";
        }

        /* -------------------- helpers -------------------- */

        private static decimal DecimalParse(string s)
        {
            decimal d; if (!decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out d)) d = 0m; return d;
        }
        private static int? ParseNullableInt(string s)
        {
            int v; if (int.TryParse(s, out v)) return v; return null;
        }
        private static DateTime? ParseNullableUtc(string s)
        {
            DateTime dt; if (DateTime.TryParse(s, null, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out dt)) return dt; return null;
        }

        private void Toast(string msg)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), Guid.NewGuid().ToString(), "M.toast({html:'" + Server.HtmlEncode(msg) + "'});", true);
        }
        private void HandleSqlException(SqlException ex)
        {
            if (ex.Number == 2627 || ex.Number == 2601)
                Toast("Duplicate code not allowed.");
            else throw ex;
        }
    }
}
