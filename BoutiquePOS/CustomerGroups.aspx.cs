using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using BoutiquePOS.Data; // Db.GetConnection(), Db.EnsureOpen(con)

namespace BoutiquePOS
{
    public partial class CustomerGroups : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            // Use classic WebForms validators (no unobtrusive)
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindGrid();
                MUpdateTextFields();
            }
        }

        private void BindGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT CustomerGroupId, Code, Name
FROM dbo.CustomerGroup
WHERE (@q IS NULL OR @q='' OR Code LIKE @like OR Name LIKE @like)
ORDER BY CustomerGroupId DESC;", con))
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
SELECT CustomerGroupId, Code, Name
FROM dbo.CustomerGroup
WHERE CustomerGroupId=@Id;", con))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        hfId.Value = Convert.ToString(r["CustomerGroupId"]);
                        txtCode.Text = Convert.ToString(r["Code"]);
                        txtName.Text = Convert.ToString(r["Name"]);
                        lblMsg.Text = "";
                    }
                }
            }
            Toast("Loaded for edit.");
            MUpdateTextFields();
        }

        protected void btnNew_Click(object sender, EventArgs e)
        {
            ClearForm();
            Toast("Ready for a new group.");
            MUpdateTextFields();
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            int id = 0;
            int.TryParse(hfId.Value, out id);

            string code = (txtCode.Text ?? "").Trim();
            string name = (txtName.Text ?? "").Trim();

            if (id == 0)
                InsertGroup(code, name);
            else
                UpdateGroup(id, code, name);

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
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.CustomerGroup WHERE CustomerGroupId=@Id;", con))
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
                // In use by CustomerGroupMember
                if (ex.Number == 547)
                {
                    lblMsg.Text = "Cannot delete: this group is in use.";
                    return;
                }
                throw;
            }
        }

        private void InsertGroup(string code, string name)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.CustomerGroup (Code, Name)
VALUES (@Code, @Name);", con))
                {
                    cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 50).Value = code;
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 120).Value = name;

                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }
                Toast("Group created.");
                ClearForm();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    lblMsg.Text = "Duplicate Code. Please choose a different Code.";
                    return;
                }
                throw;
            }
        }

        private void UpdateGroup(int id, string code, string name)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.CustomerGroup
SET Code=@Code, Name=@Name
WHERE CustomerGroupId=@Id;", con))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 50).Value = code;
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 120).Value = name;

                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }
                Toast("Group updated.");
                ClearForm();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    lblMsg.Text = "Duplicate Code. Please choose a different Code.";
                    return;
                }
                throw;
            }
        }

        private void ClearForm()
        {
            hfId.Value = "0";
            txtCode.Text = "";
            txtName.Text = "";
            lblMsg.Text = "";
        }

        private void MUpdateTextFields()
        {
            string js = @"
try{
  if(window.M && M.updateTextFields){ M.updateTextFields(); }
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
