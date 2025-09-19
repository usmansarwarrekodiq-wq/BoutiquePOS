using BoutiquePOS.Data;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Xml.Linq;

namespace BoutiquePOS.Web
{
    public partial class PaymentMethod : Page
    {
        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindGrid();
                btnDelete.Enabled = false;
            }
        }

        private void BindGrid()
        {
            string search = txtSearch.Text.Trim();
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand())
            {
                cmd.Connection = con;
                cmd.CommandText = @"
SELECT PaymentMethodId, Code, Name, IsCash, IsActive
FROM dbo.PaymentMethod
WHERE (@q = '' OR Code LIKE '%' + @q + '%' OR Name LIKE '%' + @q + '%')
ORDER BY Code";
                cmd.Parameters.Add("@q", SqlDbType.NVarChar, 120).Value = search;

                Db.EnsureOpen(con);
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    DataTable dt = new DataTable();
                    dt.Load(rdr);
                    gv.DataSource = dt;
                    gv.DataBind();
                }
            }
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }

        private void ClearForm()
        {
            hfId.Value = string.Empty;
            txtCode.Text = string.Empty;
            txtName.Text = string.Empty;
            chkIsCash.Checked = false;
            chkIsActive.Checked = true;
            btnDelete.Enabled = false;
            gv.SelectedIndex = -1;
        }

        protected void btnNew_Click(object sender, EventArgs e)
        {
            ClearForm();
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            int id;
            bool isUpdate = int.TryParse(hfId.Value, out id) && id > 0;

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand())
            {
                cmd.Connection = con;

                if (isUpdate)
                {
                    cmd.CommandText = @"
UPDATE dbo.PaymentMethod
SET Code = @Code, Name = @Name, IsCash = @IsCash, IsActive = @IsActive
WHERE PaymentMethodId = @Id";
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                }
                else
                {
                    cmd.CommandText = @"
INSERT INTO dbo.PaymentMethod (Code, Name, IsCash, IsActive)
VALUES (@Code, @Name, @IsCash, @IsActive)";
                }

                cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 40).Value = txtCode.Text.Trim();
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 120).Value = txtName.Text.Trim();
                cmd.Parameters.Add("@IsCash", SqlDbType.Bit).Value = chkIsCash.Checked;
                cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = chkIsActive.Checked;

                try
                {
                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                    ScriptManager.RegisterStartupScript(this, GetType(), "t1", "Toast('Saved successfully');", true);
                    ClearForm();
                    BindGrid();
                }
                catch (SqlException ex)
                {
                    if (ex.Number == 2627 || ex.Number == 2601)
                    {
                        // Unique index on Code
                        ScriptManager.RegisterStartupScript(this, GetType(), "tdup", "Toast('Duplicate Code. Please use a unique code.');", true);
                    }
                    else
                    {
                        ScriptManager.RegisterStartupScript(this, GetType(), "tErr", "Toast('Error: " + Safe(ex.Message) + "');", true);
                    }
                }
            }
        }

        protected void btnDelete_Click(object sender, EventArgs e)
        {
            int id;
            if (!int.TryParse(hfId.Value, out id) || id <= 0) return;

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.PaymentMethod WHERE PaymentMethodId = @Id", con))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                try
                {
                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                    ScriptManager.RegisterStartupScript(this, GetType(), "t2", "Toast('Deleted');", true);
                    ClearForm();
                    BindGrid();
                }
                catch (SqlException ex)
                {
                    // FK usage friendly message
                    ScriptManager.RegisterStartupScript(this, GetType(), "tDelErr", "Toast('Cannot delete: in use by existing records. Deactivate instead.');", true);
                }
            }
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
SELECT PaymentMethodId, Code, Name, IsCash, IsActive
FROM dbo.PaymentMethod WHERE PaymentMethodId = @Id", con))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                Db.EnsureOpen(con);
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (rdr.Read())
                    {
                        hfId.Value = rdr["PaymentMethodId"].ToString();
                        txtCode.Text = Convert.ToString(rdr["Code"]);
                        txtName.Text = Convert.ToString(rdr["Name"]);
                        chkIsCash.Checked = Convert.ToBoolean(rdr["IsCash"]);
                        chkIsActive.Checked = Convert.ToBoolean(rdr["IsActive"]);
                        btnDelete.Enabled = true;
                    }
                }
            }
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt2", "M.updateTextFields();", true);
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            gv.PageIndex = 0;
            BindGrid();
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            txtSearch.Text = string.Empty;
            gv.PageIndex = 0;
            BindGrid();
        }

        private static string Safe(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("'", "").Replace("\"", "");
        }
    }
}
