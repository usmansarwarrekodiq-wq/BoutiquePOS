using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class UserSessionsPage : Page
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
                JsRefresh();
            }
        }

        private void Toast(string message)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "toast",
                "M.toast({html: " + ToJsString(message) + "});", true);
        }

        private string ToJsString(string s)
        {
            if (s == null) s = "";
            return "'" + s.Replace("\\", "\\\\").Replace("'", "\\'") + "'";
        }

        private void JsRefresh()
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "mupd", "setTimeout(function(){M.updateTextFields();},0);", true);
        }

        protected void BtnApply_Click(object sender, EventArgs e)
        {
            GV.PageIndex = 0;
            BindGrid();
            JsRefresh();
        }

        protected void BtnClear_Click(object sender, EventArgs e)
        {
            TxtSearch.Text = "";
            TxtFrom.Text = "";
            TxtTo.Text = "";
            ChkActiveOnly.Checked = true;
            HfSessionId.Value = "";
            GV.PageIndex = 0;
            BindGrid();
            JsRefresh();
        }

        private DateTime? ParseDate(string s)
        {
            DateTime d;
            if (!string.IsNullOrWhiteSpace(s) && DateTime.TryParse(s, out d))
                return d;
            return null;
        }

        private void BindGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT us.SessionId, us.IssuedAtUtc, us.ExpiresAtUtc, us.LastSeenUtc, us.IsRevoked,
                       (u.Username) AS UserLabel,
                       (CASE WHEN sh.ShopId IS NULL THEN '' ELSE (sh.Code + ' - ' + sh.Name) END) AS ShopLabel,
                       (CASE WHEN d.DeviceId IS NULL THEN '' ELSE d.DeviceLabel END) AS DeviceLabel
                FROM dbo.UserSession us
                INNER JOIN dbo.[User] u ON u.UserId = us.UserId
                LEFT JOIN dbo.Shop sh ON sh.ShopId = us.ShopId
                LEFT JOIN dbo.Device d ON d.DeviceId = us.DeviceId
                WHERE (@q IS NULL OR @q = ''
                       OR u.Username LIKE '%' + @q + '%'
                       OR sh.Code LIKE '%' + @q + '%'
                       OR d.DeviceLabel LIKE '%' + @q + '%')
                  AND (@fromUtc IS NULL OR us.IssuedAtUtc >= @fromUtc)
                  AND (@toUtc IS NULL OR us.IssuedAtUtc < DATEADD(day,1,@toUtc))
                  AND (@activeOnly = 0 OR (us.IsRevoked=0 AND us.ExpiresAtUtc > SYSUTCDATETIME()))
                ORDER BY us.IssuedAtUtc DESC;", con))
            {
                Db.EnsureOpen(con);
                object q = (object)TxtSearch.Text ?? DBNull.Value;
                object fromUtc = ParseDate(TxtFrom.Text) ?? (object)DBNull.Value;
                object toUtc = ParseDate(TxtTo.Text) ?? (object)DBNull.Value;
                int activeOnly = ChkActiveOnly.Checked ? 1 : 0;

                cmd.Parameters.AddWithValue("@q", q);
                cmd.Parameters.AddWithValue("@fromUtc", fromUtc);
                cmd.Parameters.AddWithValue("@toUtc", toUtc);
                cmd.Parameters.AddWithValue("@activeOnly", activeOnly);

                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    GV.DataSource = dt;
                    GV.DataBind();
                }
            }
        }

        protected void GV_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GV.PageIndex = e.NewPageIndex;
            BindGrid();
            JsRefresh();
        }

        protected void GV_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "select")
            {
                int i = Convert.ToInt32(e.CommandArgument);
                string sid = Convert.ToString(GV.DataKeys[i].Value);
                HfSessionId.Value = sid;
                Toast("Selected: " + sid);
            }
        }

        protected void BtnRevoke_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(HfSessionId.Value))
            {
                Toast("Select a session first.");
                return;
            }

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
                    UPDATE dbo.UserSession
                    SET IsRevoked=1, ExpiresAtUtc = CASE WHEN ExpiresAtUtc > SYSUTCDATETIME() THEN SYSUTCDATETIME() ELSE ExpiresAtUtc END
                    WHERE SessionId=@sid;", con))
                {
                    Db.EnsureOpen(con);
                    Guid sid;
                    if (!Guid.TryParse(HfSessionId.Value, out sid))
                    {
                        Toast("Invalid SessionId.");
                        return;
                    }
                    cmd.Parameters.AddWithValue("@sid", sid);
                    int n = cmd.ExecuteNonQuery();
                    if (n > 0) Toast("Session revoked."); else Toast("Nothing updated.");
                }
                BindGrid();
            }
            catch (SqlException ex)
            {
                Toast("Error: " + ex.Message);
            }
            JsRefresh();
        }
    }
}
