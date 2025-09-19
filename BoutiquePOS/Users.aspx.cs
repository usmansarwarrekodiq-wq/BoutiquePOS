using System;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Web.UI;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class Users : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
        
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindShops();
                BindRoles();
                LoadGrid();
                PushUserAutocomplete();
            }
        }

        private void BindShops()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT ShopId, Name FROM dbo.Shop WHERE IsActive=1 ORDER BY Name", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    DdlShop.DataSource = dt;
                    DdlShop.DataTextField = "Name";
                    DdlShop.DataValueField = "ShopId";
                    DdlShop.DataBind();
                    DdlShop.Items.Insert(0, new System.Web.UI.WebControls.ListItem("-- select --", ""));
                }
            }
        }

        private void BindRoles()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT RoleId, Code FROM dbo.Role ORDER BY Code", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    DdlRole.DataSource = dt;
                    DdlRole.DataTextField = "Code";
                    DdlRole.DataValueField = "RoleId";
                    DdlRole.DataBind();
                    DdlRole.Items.Insert(0, new System.Web.UI.WebControls.ListItem("-- select --", ""));
                }
            }
        }

        private void LoadGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 500 u.UserId, u.Username, (u.FirstName + ' ' + u.LastName) AS FullName, u.Email, u.Phone, u.IsBlocked
FROM dbo.[User] u
WHERE (@q IS NULL OR @q='' OR u.Username LIKE '%'+@q+'%' OR u.FirstName LIKE '%'+@q+'%' OR u.LastName LIKE '%'+@q+'%' OR u.Phone LIKE '%'+@q+'%')
ORDER BY u.UserId DESC;", con))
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
            // load roles for selected user (if any)
            LoadUserRoles();
        }

        protected void GV_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        { GV.PageIndex = e.NewPageIndex; LoadGrid(); }

        protected void GV_SelectedIndexChanged(object sender, EventArgs e)
        {
            int id = Convert.ToInt32(GV.SelectedDataKey.Value);
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"SELECT UserId, Username, FirstName, LastName, Email, Phone, IsBlocked FROM dbo.[User] WHERE UserId=@id", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HFId.Value = r["UserId"].ToString();
                        TxtUsername.Text = Convert.ToString(r["Username"]);
                        TxtFirst.Text = Convert.ToString(r["FirstName"]);
                        TxtLast.Text = Convert.ToString(r["LastName"]);
                        TxtEmail.Text = r["Email"] == DBNull.Value ? "" : Convert.ToString(r["Email"]);
                        TxtPhone.Text = r["Phone"] == DBNull.Value ? "" : Convert.ToString(r["Phone"]);
                        ChkBlocked.Checked = Convert.ToBoolean(r["IsBlocked"]);
                    }
                }
            }
            LoadUserRoles();
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }

        protected void BtnSearch_Click(object sender, EventArgs e) { LoadGrid(); PushUserAutocomplete(); }

        protected void BtnNew_Click(object sender, EventArgs e)
        {
            HFId.Value = string.Empty;
            TxtUsername.Text = ""; TxtPassword.Text = "";
            TxtFirst.Text = ""; TxtLast.Text = "";
            TxtEmail.Text = ""; TxtPhone.Text = "";
            ChkBlocked.Checked = false;
            GV.SelectedIndex = -1;
            GVUserRoles.DataSource = null; GVUserRoles.DataBind();
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            string username = TxtUsername.Text.Trim();
            string first = TxtFirst.Text.Trim();
            string last = TxtLast.Text.Trim();
            string email = TxtEmail.Text.Trim();
            string phone = TxtPhone.Text.Trim();
            bool blocked = ChkBlocked.Checked;
            string password = TxtPassword.Text;

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);

                if (string.IsNullOrEmpty(HFId.Value))
                {
                    byte[] salt; byte[] hash = HashPassword(password, out salt);
                    using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.[User] (Username, PasswordHash, PasswordSalt, FirstName, LastName, Email, Phone, IsBlocked, CreatedAtUtc)
VALUES (@u, @ph, @ps, @f, @l, @e, @p, @b, SYSUTCDATETIME());", con))
                    {
                        cmd.Parameters.Add("@u", SqlDbType.NVarChar, 60).Value = username;
                        cmd.Parameters.Add("@ph", SqlDbType.VarBinary, 256).Value = (object)hash ?? DBNull.Value;
                        cmd.Parameters.Add("@ps", SqlDbType.VarBinary, 128).Value = (object)salt ?? DBNull.Value;
                        cmd.Parameters.Add("@f", SqlDbType.NVarChar, 60).Value = first;
                        cmd.Parameters.Add("@l", SqlDbType.NVarChar, 60).Value = last;
                        cmd.Parameters.Add("@e", SqlDbType.NVarChar, 120).Value = (object)(email.Length == 0 ? null : email) ?? DBNull.Value;
                        cmd.Parameters.Add("@p", SqlDbType.NVarChar, 50).Value = (object)(phone.Length == 0 ? null : phone) ?? DBNull.Value;
                        cmd.Parameters.Add("@b", SqlDbType.Bit).Value = blocked;
                        try { cmd.ExecuteNonQuery(); Toast("Saved."); }
                        catch (SqlException ex) { HandleSqlException(ex); }
                    }
                }
                else
                {
                    // update; if password provided, reset hash+salt
                    if (!string.IsNullOrWhiteSpace(password))
                    {
                        byte[] salt; byte[] hash = HashPassword(password, out salt);
                        using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.[User] SET Username=@u, PasswordHash=@ph, PasswordSalt=@ps, FirstName=@f, LastName=@l, Email=@e, Phone=@p, IsBlocked=@b
WHERE UserId=@id;", con))
                        {
                            cmd.Parameters.Add("@u", SqlDbType.NVarChar, 60).Value = username;
                            cmd.Parameters.Add("@ph", SqlDbType.VarBinary, 256).Value = (object)hash ?? DBNull.Value;
                            cmd.Parameters.Add("@ps", SqlDbType.VarBinary, 128).Value = (object)salt ?? DBNull.Value;
                            cmd.Parameters.Add("@f", SqlDbType.NVarChar, 60).Value = first;
                            cmd.Parameters.Add("@l", SqlDbType.NVarChar, 60).Value = last;
                            cmd.Parameters.Add("@e", SqlDbType.NVarChar, 120).Value = (object)(email.Length == 0 ? null : email) ?? DBNull.Value;
                            cmd.Parameters.Add("@p", SqlDbType.NVarChar, 50).Value = (object)(phone.Length == 0 ? null : phone) ?? DBNull.Value;
                            cmd.Parameters.Add("@b", SqlDbType.Bit).Value = blocked;
                            cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);
                            try { cmd.ExecuteNonQuery(); Toast("Updated."); }
                            catch (SqlException ex) { HandleSqlException(ex); }
                        }
                    }
                    else
                    {
                        using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.[User] SET Username=@u, FirstName=@f, LastName=@l, Email=@e, Phone=@p, IsBlocked=@b
WHERE UserId=@id;", con))
                        {
                            cmd.Parameters.Add("@u", SqlDbType.NVarChar, 60).Value = username;
                            cmd.Parameters.Add("@f", SqlDbType.NVarChar, 60).Value = first;
                            cmd.Parameters.Add("@l", SqlDbType.NVarChar, 60).Value = last;
                            cmd.Parameters.Add("@e", SqlDbType.NVarChar, 120).Value = (object)(email.Length == 0 ? null : email) ?? DBNull.Value;
                            cmd.Parameters.Add("@p", SqlDbType.NVarChar, 50).Value = (object)(phone.Length == 0 ? null : phone) ?? DBNull.Value;
                            cmd.Parameters.Add("@b", SqlDbType.Bit).Value = blocked;
                            cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);
                            try { cmd.ExecuteNonQuery(); Toast("Updated."); }
                            catch (SqlException ex) { HandleSqlException(ex); }
                        }
                    }
                }
            }

            LoadGrid();
            PushUserAutocomplete();
        }

        protected void BtnDelete_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(HFId.Value)) { Toast("Select a row first."); return; }
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.[User] WHERE UserId=@id", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);
                try { cmd.ExecuteNonQuery(); BtnNew_Click(null, null); Toast("Deleted."); }
                catch (SqlException ex)
                {
                    if (ex.Number == 547) Toast("Can't delete: user is referenced.");
                    else throw;
                }
            }
            LoadGrid();
            PushUserAutocomplete();
        }

        // --- UserShopRole handling ---
        private void LoadUserRoles()
        {
            if (GV.SelectedDataKey == null && string.IsNullOrEmpty(HFId.Value))
            { GVUserRoles.DataSource = null; GVUserRoles.DataBind(); return; }

            int userId = !string.IsNullOrEmpty(HFId.Value) ? Convert.ToInt32(HFId.Value) : Convert.ToInt32(GV.SelectedDataKey.Value);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT CAST(usr.UserId AS NVARCHAR(20)) + ':' + CAST(usr.ShopId AS NVARCHAR(20)) + ':' + CAST(usr.RoleId AS NVARCHAR(20)) AS [Key],
       s.Name AS ShopName, r.Code AS RoleCode
FROM dbo.UserShopRole usr
JOIN dbo.Shop s ON s.ShopId = usr.ShopId
JOIN dbo.Role r ON r.RoleId = usr.RoleId
WHERE usr.UserId=@uid
ORDER BY s.Name, r.Code;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@uid", SqlDbType.Int).Value = userId;
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    GVUserRoles.DataSource = dt;
                    GVUserRoles.DataBind();
                }
            }
        }

        protected void BtnAddUserRole_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(HFId.Value)) { Toast("Select a user first."); return; }
            if (string.IsNullOrEmpty(DdlShop.SelectedValue) || string.IsNullOrEmpty(DdlRole.SelectedValue))
            { Toast("Select shop and role."); return; }

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("INSERT INTO dbo.UserShopRole (UserId, ShopId, RoleId) VALUES (@u,@s,@r);", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@u", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);
                cmd.Parameters.Add("@s", SqlDbType.Int).Value = Convert.ToInt32(DdlShop.SelectedValue);
                cmd.Parameters.Add("@r", SqlDbType.Int).Value = Convert.ToInt32(DdlRole.SelectedValue);
                try { cmd.ExecuteNonQuery(); Toast("Role assigned."); LoadUserRoles(); }
                catch (SqlException ex)
                {
                    if (ex.Number == 2627 || ex.Number == 2601) Toast("Already assigned.");
                    else throw;
                }
            }
        }

        protected void GVUserRoles_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        { GVUserRoles.PageIndex = e.NewPageIndex; LoadUserRoles(); }

        protected void BtnRemoveUserRole_Click(object sender, EventArgs e)
        {
            if (GVUserRoles.SelectedDataKey == null || string.IsNullOrEmpty(HFId.Value))
            { Toast("Select a role row."); return; }

            string key = GVUserRoles.SelectedDataKey.Value.ToString(); // userId:shopId:roleId
            string[] parts = key.Split(':');
            int uid = Convert.ToInt32(parts[0]);
            int sid = Convert.ToInt32(parts[1]);
            int rid = Convert.ToInt32(parts[2]);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.UserShopRole WHERE UserId=@u AND ShopId=@s AND RoleId=@r;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@u", SqlDbType.Int).Value = uid;
                cmd.Parameters.Add("@s", SqlDbType.Int).Value = sid;
                cmd.Parameters.Add("@r", SqlDbType.Int).Value = rid;
                try { cmd.ExecuteNonQuery(); Toast("Removed."); LoadUserRoles(); }
                catch (SqlException ex)
                {
                    if (ex.Number == 547) Toast("Can't remove: in use.");
                    else throw;
                }
            }
        }

        // --- Helpers ---
        private static byte[] HashPassword(string password, out byte[] salt)
        {
            if (string.IsNullOrEmpty(password)) { salt = null; return null; }
            using (var rng = new RNGCryptoServiceProvider())
            {
                salt = new byte[16]; rng.GetBytes(salt);
            }
            using (var sha = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(password);
                byte[] salted = new byte[salt.Length + bytes.Length];
               // Buffer.BlockCopy(salt, 0, salted, 0, salt.Length);
               // Buffer.BlockCopy(bytes, 0, salted, salt.Length, bytes.Length);
                return sha.ComputeHash(salted);
            }
        }

        private void PushUserAutocomplete()
        {
            // Prepare small username/name list for Materialize autocomplete on search box
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT TOP 100 (Username + ' — ' + FirstName + ' ' + LastName) AS Label FROM dbo.[User] ORDER BY UserId DESC", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    System.Text.StringBuilder sb = new System.Text.StringBuilder();
                    sb.Append("window._userSearch={");
                    bool first = true;
                    while (r.Read())
                    {
                        string label = Convert.ToString(r["Label"]);
                        if (!first) sb.Append(",");
                        first = false;
                        // Materialize expects { 'text': null } for basic suggestions
                        sb.Append("'").Append(label.Replace("'", "\\'")).Append("':null");
                    }
                    sb.Append("};");
                    ScriptManager.RegisterStartupScript(this, GetType(), "ac_users", sb.ToString(), true);
                }
            }
        }

        private void Toast(string msg)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), Guid.NewGuid().ToString(), "M.toast({html:'" + Server.HtmlEncode(msg) + "'});", true);
        }

        private void HandleSqlException(SqlException ex)
        {
            if (ex.Number == 2627 || ex.Number == 2601) Toast("Duplicate Username not allowed.");
            else throw ex;
        }
    }
}
