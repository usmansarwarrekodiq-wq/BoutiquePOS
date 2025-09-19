using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class AuditLogPage : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadShops();
                LoadUsers();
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

        private void LoadShops()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT ShopId, Code + ' - ' + Name AS Label FROM dbo.Shop ORDER BY Code;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    DdlShop.Items.Clear();
                    DdlShop.Items.Add(new ListItem("-- any shop --", ""));
                    while (r.Read())
                        DdlShop.Items.Add(new ListItem(Convert.ToString(r["Label"]), Convert.ToString(r["ShopId"])));
                }
            }
        }

        private void LoadUsers()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT UserId, Username + ' (' + FirstName + ' ' + LastName + ')' AS Label FROM dbo.[User] ORDER BY Username;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    DdlUser.Items.Clear();
                    DdlUser.Items.Add(new ListItem("-- any user --", ""));
                    while (r.Read())
                        DdlUser.Items.Add(new ListItem(Convert.ToString(r["Label"]), Convert.ToString(r["UserId"])));
                }
            }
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
            DdlShop.SelectedIndex = 0;
            DdlUser.SelectedIndex = 0;
            TxtFrom.Text = "";
            TxtTo.Text = "";
            GV.PageIndex = 0;
            PnlDetails.Visible = false;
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
                SELECT a.AuditId, a.CreatedAtUtc,
                       a.Action, a.Entity, a.EntityId, a.Details,
                       (CASE WHEN s.ShopId IS NULL THEN '' ELSE (s.Code + ' - ' + s.Name) END) AS ShopLabel,
                       (CASE WHEN u.UserId IS NULL THEN '' ELSE u.Username END) AS UserLabel
                FROM dbo.AuditLog a
                LEFT JOIN dbo.Shop s ON s.ShopId=a.ShopId
                LEFT JOIN dbo.[User] u ON u.UserId=a.UserId
                WHERE (@q IS NULL OR @q = '' 
                        OR a.Action LIKE '%' + @q + '%'
                        OR a.Entity LIKE '%' + @q + '%'
                        OR a.Details LIKE '%' + @q + '%')
                  AND (@shopId IS NULL OR a.ShopId=@shopId)
                  AND (@userId IS NULL OR a.UserId=@userId)
                  AND (@fromUtc IS NULL OR a.CreatedAtUtc >= @fromUtc)
                  AND (@toUtc IS NULL OR a.CreatedAtUtc < DATEADD(day,1,@toUtc))
                ORDER BY a.AuditId DESC;", con))
            {
                Db.EnsureOpen(con);
                object q = (object)TxtSearch.Text ?? DBNull.Value;
                object shopId = string.IsNullOrEmpty(DdlShop.SelectedValue) ? (object)DBNull.Value : Convert.ToInt32(DdlShop.SelectedValue);
                object userId = string.IsNullOrEmpty(DdlUser.SelectedValue) ? (object)DBNull.Value : Convert.ToInt32(DdlUser.SelectedValue);
                object fromUtc = ParseDate(TxtFrom.Text) ?? (object)DBNull.Value;
                object toUtc = ParseDate(TxtTo.Text) ?? (object)DBNull.Value;

                cmd.Parameters.AddWithValue("@q", q);
                cmd.Parameters.AddWithValue("@shopId", shopId);
                cmd.Parameters.AddWithValue("@userId", userId);
                cmd.Parameters.AddWithValue("@fromUtc", fromUtc);
                cmd.Parameters.AddWithValue("@toUtc", toUtc);

                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    // Shorten details for grid
                    dt.Columns.Add("DetailsShort", typeof(string));
                    foreach (DataRow row in dt.Rows)
                    {
                        string d = Convert.ToString(row["Details"]);
                        if (d != null && d.Length > 120) d = d.Substring(0, 117) + "...";
                        row["DetailsShort"] = d;
                    }
                    GV.DataSource = dt;
                    GV.DataBind();
                }
            }
            PnlDetails.Visible = false;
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
                long id = Convert.ToInt64(GV.DataKeys[i].Value);
                LoadDetails(id);
            }
        }

        private void LoadDetails(long id)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT Details FROM dbo.AuditLog WHERE AuditId=@id", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@id", id);
                object d = cmd.ExecuteScalar();
                preDetails.InnerText = d == null ? "" : Convert.ToString(d);
                PnlDetails.Visible = true;
            }
            JsRefresh();
        }
    }
}
