using BoutiquePOS.Data;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;

namespace BoutiquePOS
{
    public partial class Suppliers : System.Web.UI.Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            // Match your validators behavior across pages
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
SELECT SupplierId, Code, Name, Email, Phone, Address, IsActive
FROM dbo.Supplier
WHERE (@q IS NULL OR @q = '' OR
      (Code LIKE @like OR Name LIKE @like OR Email LIKE @like OR Phone LIKE @like))
ORDER BY SupplierId DESC;", con))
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
SELECT SupplierId, Code, Name, Email, Phone, Address, IsActive
FROM dbo.Supplier
WHERE SupplierId=@id;", con))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                  Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        hfId.Value = Convert.ToString(r["SupplierId"]);
                        txtCode.Text = Convert.ToString(r["Code"]);
                        txtName.Text = Convert.ToString(r["Name"]);
                        txtEmail.Text = Convert.ToString(r["Email"]);
                        txtPhone.Text = Convert.ToString(r["Phone"]);
                        txtAddress.Text = Convert.ToString(r["Address"]);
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

            string code = (txtCode.Text ?? "").Trim();
            string name = (txtName.Text ?? "").Trim();
            string email = (txtEmail.Text ?? "").Trim();
            string phone = (txtPhone.Text ?? "").Trim();
            string address = (txtAddress.Text ?? "").Trim();
            bool active = chkIsActive.Checked;

            int id;
            if (int.TryParse(hfId.Value, out id) && id > 0)
            {
                UpdateSupplier(id, code, name, email, phone, address, active);
            }
            else
            {
                CreateSupplier(code, name, email, phone, address, active);
            }

            BindGrid();
        }

        private void CreateSupplier(string code, string name, string email, string phone, string address, bool active)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.Supplier (Code, Name, Email, Phone, Address, IsActive)
VALUES (@Code, @Name, @Email, @Phone, @Address, @IsActive);", con))
                {
                    cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 50).Value = code;
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 200).Value = name;
                    if (string.IsNullOrEmpty(email)) cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 120).Value = DBNull.Value; else cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 120).Value = email;
                    if (string.IsNullOrEmpty(phone)) cmd.Parameters.Add("@Phone", SqlDbType.NVarChar, 50).Value = DBNull.Value; else cmd.Parameters.Add("@Phone", SqlDbType.NVarChar, 50).Value = phone;
                    if (string.IsNullOrEmpty(address)) cmd.Parameters.Add("@Address", SqlDbType.NVarChar, 300).Value = DBNull.Value; else cmd.Parameters.Add("@Address", SqlDbType.NVarChar, 300).Value = address;
                    cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = active;

                      Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }

                Toast("Supplier created.");
                ClearForm();
            }
            catch (SqlException ex)
            {
                // 2627/2601 unique Code
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    Toast("Duplicate: a supplier with this Code already exists.");
                }
                else
                {
                    Toast("Error: " + ex.Message);
                }
            }
        }

        private void UpdateSupplier(int id, string code, string name, string email, string phone, string address, bool active)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.Supplier
SET Code=@Code, Name=@Name, Email=@Email, Phone=@Phone, Address=@Address, IsActive=@IsActive
WHERE SupplierId=@Id;", con))
                {
                    cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 50).Value = code;
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 200).Value = name;
                    if (string.IsNullOrEmpty(email)) cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 120).Value = DBNull.Value; else cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 120).Value = email;
                    if (string.IsNullOrEmpty(phone)) cmd.Parameters.Add("@Phone", SqlDbType.NVarChar, 50).Value = DBNull.Value; else cmd.Parameters.Add("@Phone", SqlDbType.NVarChar, 50).Value = phone;
                    if (string.IsNullOrEmpty(address)) cmd.Parameters.Add("@Address", SqlDbType.NVarChar, 300).Value = DBNull.Value; else cmd.Parameters.Add("@Address", SqlDbType.NVarChar, 300).Value = address;
                    cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = active;
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

                      Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }

                Toast("Supplier updated.");
                ClearForm();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    Toast("Duplicate: a supplier with this Code already exists.");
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
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Supplier WHERE SupplierId=@Id;", con))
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
                // 547 FK violation (e.g., referenced by PurchaseOrder / SupplierReturn)
                if (ex.Number == 547)
                {
                    Toast("Cannot delete: this supplier is referenced by other records.");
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
            txtCode.Text = "";
            txtName.Text = "";
            txtEmail.Text = "";
            txtPhone.Text = "";
            txtAddress.Text = "";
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
