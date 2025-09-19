using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using BoutiquePOS.Data; // match your project namespace where Db.GetConnection() lives

namespace BoutiquePOS
{
    public partial class Roles : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            // Per your rule: turn off unobtrusive validators so WebForms validators render properly
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadRolesGrid();
                LoadAllPermissions(-1); // nothing selected yet
            }
        }

        // ========= Roles list =========
        private void LoadRolesGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 500 RoleId, Code, Name, IsSystem
FROM dbo.Role
WHERE (@q IS NULL OR @q='' OR Code LIKE '%'+@q+'%' OR Name LIKE '%'+@q+'%')
ORDER BY RoleId DESC;", con))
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

        protected void BtnSearch_Click(object sender, EventArgs e)
        { LoadRolesGrid(); }

        protected void GV_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GV.PageIndex = e.NewPageIndex;
            LoadRolesGrid();
        }

        protected void GV_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Select")
            {
                int index = Convert.ToInt32(e.CommandArgument);
                GV.SelectedIndex = index;
                GV_SelectedIndexChanged(sender, EventArgs.Empty);
            }
        }

        protected void GV_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (GV.SelectedDataKey == null) return;
            int id = Convert.ToInt32(GV.SelectedDataKey.Value);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT RoleId, Code, Name, IsSystem FROM dbo.Role WHERE RoleId=@id", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HFId.Value = r["RoleId"].ToString();
                        TxtCode.Text = Convert.ToString(r["Code"]);
                        TxtName.Text = Convert.ToString(r["Name"]);
                        ChkSystem.Checked = Convert.ToBoolean(r["IsSystem"]);
                    }
                }
            }

            LoadAllPermissions(id);
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }

        protected void BtnNew_Click(object sender, EventArgs e)
        {
            HFId.Value = string.Empty;
            TxtCode.Text = string.Empty;
            TxtName.Text = string.Empty;
            ChkSystem.Checked = false;
            GV.SelectedIndex = -1;
            LoadAllPermissions(-1);
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            string code = TxtCode.Text.Trim();
            string name = TxtName.Text.Trim();
            bool isSystem = ChkSystem.Checked;

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);

                if (string.IsNullOrEmpty(HFId.Value))
                {
                    using (SqlCommand cmd = new SqlCommand(
                        @"INSERT INTO dbo.Role (Code, Name, IsSystem) VALUES (@c,@n,@s); SELECT SCOPE_IDENTITY();", con))
                    {
                        cmd.Parameters.Add("@c", SqlDbType.NVarChar, 50).Value = code;
                        cmd.Parameters.Add("@n", SqlDbType.NVarChar, 100).Value = name;
                        cmd.Parameters.Add("@s", SqlDbType.Bit).Value = isSystem;

                        try
                        {
                            object newId = cmd.ExecuteScalar();
                            HFId.Value = Convert.ToInt32(Convert.ToDecimal(newId)).ToString();
                            Toast("Role saved. Now tick permissions and click Save Permissions.");
                        }
                        catch (SqlException ex)
                        {
                            HandleSqlException(ex);
                        }
                    }
                }
                else
                {
                    using (SqlCommand cmd = new SqlCommand(
                        @"UPDATE dbo.Role SET Code=@c, Name=@n, IsSystem=@s WHERE RoleId=@id;", con))
                    {
                        cmd.Parameters.Add("@c", SqlDbType.NVarChar, 50).Value = code;
                        cmd.Parameters.Add("@n", SqlDbType.NVarChar, 100).Value = name;
                        cmd.Parameters.Add("@s", SqlDbType.Bit).Value = isSystem;
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);

                        try
                        {
                            cmd.ExecuteNonQuery();
                            Toast("Role updated.");
                        }
                        catch (SqlException ex)
                        {
                            HandleSqlException(ex);
                        }
                    }
                }
            }

            LoadRolesGrid();
            int roleId = string.IsNullOrEmpty(HFId.Value) ? -1 : Convert.ToInt32(HFId.Value);
            LoadAllPermissions(roleId);
        }

        protected void BtnDelete_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(HFId.Value)) { Toast("Select a role first."); return; }

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Role WHERE RoleId=@id", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);
                try
                {
                    cmd.ExecuteNonQuery();
                    BtnNew_Click(null, null);
                    Toast("Deleted.");
                }
                catch (SqlException ex)
                {
                    if (ex.Number == 547) Toast("Can't delete: role is in use.");
                    else throw;
                }
            }

            LoadRolesGrid();
        }

        // ========= Permissions grid (all with checkbox) =========
        private void LoadAllPermissions(int roleId)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT p.PermissionId, p.[Key], p.[Group], p.[Description],
       CASE WHEN rp.RoleId IS NULL THEN 0 ELSE 1 END AS IsAssigned
FROM dbo.Permission p
LEFT JOIN dbo.RolePermission rp
  ON rp.PermissionId = p.PermissionId AND rp.RoleId = @rid
ORDER BY p.[Group], p.[Key];", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@rid", SqlDbType.Int).Value = roleId < 0 ? -1 : roleId;

                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    GVAllPerms.DataSource = dt;
                    GVAllPerms.DataBind();
                }
            }
        }

        protected void GVAllPerms_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GVAllPerms.PageIndex = e.NewPageIndex;
            int rid = string.IsNullOrEmpty(HFId.Value) ? -1 : Convert.ToInt32(HFId.Value);
            LoadAllPermissions(rid);
        }

        protected void GVAllPerms_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;

            CheckBox cb = (CheckBox)e.Row.FindControl("ChkAssign");
            HiddenField hfAssigned = (HiddenField)e.Row.FindControl("HFAssigned");
            if (cb != null && hfAssigned != null)
            {
                int v;
                if (int.TryParse(hfAssigned.Value, out v)) cb.Checked = (v == 1);
            }
        }

        protected void BtnSavePerms_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(HFId.Value))
            {
                Toast("Save the role first, then assign permissions.");
                return;
            }

            int roleId = Convert.ToInt32(HFId.Value);

            // Gather chosen permission ids from current page
            System.Collections.Generic.List<int> selected = new System.Collections.Generic.List<int>();
            foreach (GridViewRow row in GVAllPerms.Rows)
            {
                HiddenField hfPid = (HiddenField)row.FindControl("HFPermissionId");
                CheckBox cb = (CheckBox)row.FindControl("ChkAssign");
                if (hfPid != null && cb != null && cb.Checked)
                {
                    int pid; if (int.TryParse(hfPid.Value, out pid)) selected.Add(pid);
                }
            }

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                SqlTransaction t = con.BeginTransaction();

                try
                {
                    // Clear then insert selected
                    using (SqlCommand del = new SqlCommand("DELETE FROM dbo.RolePermission WHERE RoleId=@r;", con, t))
                    {
                        del.Parameters.Add("@r", SqlDbType.Int).Value = roleId;
                        del.ExecuteNonQuery();
                    }

                    using (SqlCommand ins = new SqlCommand("INSERT INTO dbo.RolePermission (RoleId, PermissionId) VALUES (@r,@p);", con, t))
                    {
                        ins.Parameters.Add("@r", SqlDbType.Int).Value = roleId;
                        SqlParameter pp = ins.Parameters.Add("@p", SqlDbType.Int);

                        for (int i = 0; i < selected.Count; i++)
                        {
                            pp.Value = selected[i];
                            ins.ExecuteNonQuery();
                        }
                    }

                    t.Commit();
                    Toast("Permissions saved.");
                }
                catch (SqlException ex)
                {
                    try { t.Rollback(); } catch { }
                    if (ex.Number == 2627 || ex.Number == 2601) Toast("Duplicate permission assignment.");
                    else throw;
                }
            }

            LoadAllPermissions(roleId);
        }

        // ========= UI helpers =========
        private void Toast(string msg)
        {
            ScriptManager.RegisterStartupScript(
                this, GetType(), Guid.NewGuid().ToString(),
                "M.toast({html:'" + Server.HtmlEncode(msg) + "'});", true);
        }

        private void HandleSqlException(SqlException ex)
        {
            if (ex.Number == 2627 || ex.Number == 2601) Toast("Duplicate Code not allowed.");
            else throw ex;
        }
    }
}
