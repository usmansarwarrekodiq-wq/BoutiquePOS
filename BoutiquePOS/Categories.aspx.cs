using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using BoutiquePOS.Data; // Db.GetConnection(), Db.EnsureOpen(con)

namespace BoutiquePOS
{
    public partial class Categories : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            // Classic validators; avoid unobtrusive since jQuery mapping may not exist
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindParents();
                BindGrid();
                MUpdateTextFields();
            }
        }

        private void BindParents()
        {
            ddlParent.Items.Clear();
            ddlParent.Items.Add(new System.Web.UI.WebControls.ListItem("-- Root --", "")); // nullable

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT c.CategoryId, 
       CASE WHEN p.Name IS NULL THEN c.Name ELSE p.Name + N' \ ' + c.Name END AS Display
FROM dbo.Category c
LEFT JOIN dbo.Category p ON p.CategoryId=c.ParentId
ORDER BY Display;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        ddlParent.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(r["Display"]), Convert.ToString(r["CategoryId"])
                        ));
                    }
                }
            }
        }

        private void BindGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT c.CategoryId, c.Name, c.Code, c.IsActive, p.Name AS ParentName
FROM dbo.Category c
LEFT JOIN dbo.Category p ON p.CategoryId=c.ParentId
WHERE (@q IS NULL OR @q='' OR
       c.Name LIKE @like OR ISNULL(c.Code,'') LIKE @like OR ISNULL(p.Name,'') LIKE @like)
ORDER BY c.CategoryId DESC;", con))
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
SELECT CategoryId, ParentId, Name, Code, IsActive
FROM dbo.Category
WHERE CategoryId=@Id;", con))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        hfId.Value = Convert.ToString(r["CategoryId"]);

                        string parentId = r["ParentId"] == DBNull.Value ? "" : Convert.ToString(r["ParentId"]);
                        if (ddlParent.Items.FindByValue(parentId) != null) ddlParent.SelectedValue = parentId;

                        txtName.Text = Convert.ToString(r["Name"]);
                        txtCode.Text = r["Code"] == DBNull.Value ? "" : Convert.ToString(r["Code"]);
                        chkActive.Checked = Convert.ToBoolean(r["IsActive"]);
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
            Toast("Ready for a new category.");
            MUpdateTextFields();
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            int id = 0;
            int.TryParse(hfId.Value, out id);

            int? parentId = null;
            if (!string.IsNullOrEmpty(ddlParent.SelectedValue))
                parentId = Convert.ToInt32(ddlParent.SelectedValue);

            string name = (txtName.Text ?? "").Trim();
            string code = (txtCode.Text ?? "").Trim();
            bool isActive = chkActive.Checked;

            // prevent self-parenting
            if (id != 0 && parentId.HasValue && parentId.Value == id)
            {
                lblMsg.Text = "A category cannot be its own parent.";
                return;
            }

            if (id == 0)
                InsertCategory(parentId, name, code, isActive);
            else
                UpdateCategory(id, parentId, name, code, isActive);

            BindParents(); // refresh in case hierarchy changed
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
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Category WHERE CategoryId=@Id;", con))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }
                Toast("Deleted.");
                ClearForm();
                BindParents();
                BindGrid();
            }
            catch (SqlException ex)
            {
                // In use by ProductCategory, or has children
                if (ex.Number == 547)
                {
                    lblMsg.Text = "Cannot delete: this category is in use or has subcategories.";
                    return;
                }
                throw;
            }
        }

        private void InsertCategory(int? parentId, string name, string code, bool isActive)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.Category (ParentId, Name, Code, IsActive)
VALUES (@ParentId, @Name, @Code, @IsActive);", con))
                {
                    if (parentId.HasValue)
                        cmd.Parameters.Add("@ParentId", SqlDbType.Int).Value = parentId.Value;
                    else
                        cmd.Parameters.Add("@ParentId", SqlDbType.Int).Value = DBNull.Value;

                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 120).Value = name;

                    if (!string.IsNullOrEmpty(code))
                        cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 50).Value = code;
                    else
                        cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 50).Value = DBNull.Value;

                    cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = isActive ? 1 : 0;

                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }
                Toast("Category created.");
                ClearForm();
            }
            catch (SqlException ex)
            {
                // Unique (ParentId, Name)
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    lblMsg.Text = "Duplicate category under the same parent.";
                    return;
                }
                throw;
            }
        }

        private void UpdateCategory(int id, int? parentId, string name, string code, bool isActive)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.Category
SET ParentId=@ParentId, Name=@Name, Code=@Code, IsActive=@IsActive
WHERE CategoryId=@Id;", con))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

                    if (parentId.HasValue)
                        cmd.Parameters.Add("@ParentId", SqlDbType.Int).Value = parentId.Value;
                    else
                        cmd.Parameters.Add("@ParentId", SqlDbType.Int).Value = DBNull.Value;

                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 120).Value = name;

                    if (!string.IsNullOrEmpty(code))
                        cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 50).Value = code;
                    else
                        cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 50).Value = DBNull.Value;

                    cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = isActive ? 1 : 0;

                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }
                Toast("Category updated.");
                ClearForm();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    lblMsg.Text = "Duplicate category under the same parent.";
                    return;
                }
                throw;
            }
        }

        private void ClearForm()
        {
            hfId.Value = "0";
            if (ddlParent.Items.Count > 0) ddlParent.SelectedIndex = 0;
            txtName.Text = "";
            txtCode.Text = "";
            chkActive.Checked = true;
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
