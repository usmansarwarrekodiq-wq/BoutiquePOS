using BoutiquePOS.Data;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;

namespace BoutiquePOS
{
    public partial class Customers : System.Web.UI.Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindGrid();
                chkIsActive.Checked = true;
            }
        }

        private void BindGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT CustomerId, FirstName, LastName, Email, Phone, ExternalRef, BirthDate, IsActive
FROM dbo.Customer
WHERE (@q IS NULL OR @q = '' OR
      (FirstName LIKE @like OR LastName LIKE @like OR Email LIKE @like OR Phone LIKE @like OR ExternalRef LIKE @like))
ORDER BY CustomerId DESC;", con))
            {
                string q = txtSearch.Text != null ? txtSearch.Text.Trim() : "";
                cmd.Parameters.AddWithValue("@q", (object)q ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@like", "%" + (q ?? "") + "%");

             Db.EnsureOpen(con);
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    DataTable dt = new DataTable();
                    dt.Load(rdr);
                    gv.DataSource = dt;
                    gv.DataBind();
                }
            }
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            gv.PageIndex = 0;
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
SELECT CustomerId, FirstName, LastName, Email, Phone, ExternalRef, BirthDate, IsActive
FROM dbo.Customer
WHERE CustomerId=@id;", con))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
             Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        hfId.Value = r["CustomerId"].ToString();
                        txtFirstName.Text = Convert.ToString(r["FirstName"]);
                        txtLastName.Text = Convert.ToString(r["LastName"]);
                        txtEmail.Text = Convert.ToString(r["Email"]);
                        txtPhone.Text = Convert.ToString(r["Phone"]);
                        txtExternalRef.Text = Convert.ToString(r["ExternalRef"]);
                        object bd = r["BirthDate"];
                        txtBirthDate.Text = bd == DBNull.Value ? "" : Convert.ToDateTime(bd).ToString("yyyy-MM-dd");
                        chkIsActive.Checked = Convert.ToBoolean(r["IsActive"]);
                        lblMsg.Text = "";
                    }
                }
            }

            Toast("Loaded for edit.");
        }

        protected void btnNew_Click(object sender, EventArgs e)
        {
            ClearForm();
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            string first = (txtFirstName.Text ?? "").Trim();
            string last = (txtLastName.Text ?? "").Trim();
            string email = (txtEmail.Text ?? "").Trim();
            string phone = (txtPhone.Text ?? "").Trim();
            string externalRef = (txtExternalRef.Text ?? "").Trim();
            bool active = chkIsActive.Checked;

            DateTime birthDateValue;
            DateTime? birthDate = null;
            if (!string.IsNullOrEmpty(txtBirthDate.Text) &&
                DateTime.TryParseExact(txtBirthDate.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out birthDateValue))
            {
                birthDate = birthDateValue;
            }

            int id;
            if (int.TryParse(hfId.Value, out id) && id > 0)
            {
                UpdateCustomer(id, first, last, email, phone, externalRef, birthDate, active);
            }
            else
            {
                CreateCustomer(first, last, email, phone, externalRef, birthDate, active);
            }

            BindGrid();
        }

        private void CreateCustomer(string first, string last, string email, string phone, string externalRef, DateTime? birthDate, bool active)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.Customer (FirstName, LastName, Email, Phone, ExternalRef, BirthDate, IsActive, CreatedAtUtc)
VALUES (@FirstName, @LastName, @Email, @Phone, @ExternalRef, @BirthDate, @IsActive, SYSUTCDATETIME());", con))
                {
                    cmd.Parameters.Add("@FirstName", SqlDbType.NVarChar, 80).Value = first;
                    cmd.Parameters.Add("@LastName", SqlDbType.NVarChar, 80).Value = last;
                    if (string.IsNullOrEmpty(email)) cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 120).Value = DBNull.Value; else cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 120).Value = email;
                    if (string.IsNullOrEmpty(phone)) cmd.Parameters.Add("@Phone", SqlDbType.NVarChar, 50).Value = DBNull.Value; else cmd.Parameters.Add("@Phone", SqlDbType.NVarChar, 50).Value = phone;
                    if (string.IsNullOrEmpty(externalRef)) cmd.Parameters.Add("@ExternalRef", SqlDbType.NVarChar, 60).Value = DBNull.Value; else cmd.Parameters.Add("@ExternalRef", SqlDbType.NVarChar, 60).Value = externalRef;
                    if (birthDate.HasValue) cmd.Parameters.Add("@BirthDate", SqlDbType.Date).Value = birthDate.Value; else cmd.Parameters.Add("@BirthDate", SqlDbType.Date).Value = DBNull.Value;
                    cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = active;

                 Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }

                Toast("Customer created.");
                ClearForm();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    Toast("Duplicate detected (email/phone/external ref). Please check values.");
                }
                else
                {
                    Toast("Error: " + ex.Message);
                }
            }
        }

        private void UpdateCustomer(int id, string first, string last, string email, string phone, string externalRef, DateTime? birthDate, bool active)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.Customer
SET FirstName=@FirstName, LastName=@LastName, Email=@Email, Phone=@Phone, ExternalRef=@ExternalRef, BirthDate=@BirthDate, IsActive=@IsActive
WHERE CustomerId=@Id;", con))
                {
                    cmd.Parameters.Add("@FirstName", SqlDbType.NVarChar, 80).Value = first;
                    cmd.Parameters.Add("@LastName", SqlDbType.NVarChar, 80).Value = last;
                    if (string.IsNullOrEmpty(email)) cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 120).Value = DBNull.Value; else cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 120).Value = email;
                    if (string.IsNullOrEmpty(phone)) cmd.Parameters.Add("@Phone", SqlDbType.NVarChar, 50).Value = DBNull.Value; else cmd.Parameters.Add("@Phone", SqlDbType.NVarChar, 50).Value = phone;
                    if (string.IsNullOrEmpty(externalRef)) cmd.Parameters.Add("@ExternalRef", SqlDbType.NVarChar, 60).Value = DBNull.Value; else cmd.Parameters.Add("@ExternalRef", SqlDbType.NVarChar, 60).Value = externalRef;
                    if (birthDate.HasValue) cmd.Parameters.Add("@BirthDate", SqlDbType.Date).Value = birthDate.Value; else cmd.Parameters.Add("@BirthDate", SqlDbType.Date).Value = DBNull.Value;
                    cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = active;
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

                 Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }

                Toast("Customer updated.");
                ClearForm();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    Toast("Duplicate detected (email/phone/external ref). Please check values.");
                }
                else
                {
                    Toast("Error: " + ex.Message);
                }
            }
        }

        protected void btnDelete_Click(object sender, EventArgs e)
        {
            int id;
            if (!int.TryParse(hfId.Value, out id) || id <= 0)
            {
                Toast("Select a row to delete.");
                return;
            }

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
DELETE FROM dbo.Customer WHERE CustomerId=@Id;", con))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                 Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }

                Toast("Deleted.");
                ClearForm();
                BindGrid();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547)
                {
                    Toast("Cannot delete: this customer is referenced by other records.");
                }
                else
                {
                    Toast("Error: " + ex.Message);
                }
            }
        }

        private void ClearForm()
        {
            hfId.Value = "";
            txtFirstName.Text = "";
            txtLastName.Text = "";
            txtEmail.Text = "";
            txtPhone.Text = "";
            txtExternalRef.Text = "";
            txtBirthDate.Text = "";
            chkIsActive.Checked = true;
            lblMsg.Text = "";
        }

        private void Toast(string message)
        {
            string safe = (message ?? "").Replace("\\", "\\\\").Replace("'", "\\'");
            string js = "try{M&&M.toast&&M.toast({html:'" + safe + "'});}catch(_){ }";
            ScriptManager.RegisterStartupScript(this, GetType(), "toast" + DateTime.UtcNow.Ticks, js, true);
        }
    }
}
