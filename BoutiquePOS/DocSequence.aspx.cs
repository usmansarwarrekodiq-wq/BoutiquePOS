using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class DocSequencePage : Page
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
            using (SqlCommand cmd = new SqlCommand("SELECT ShopId, Code + ' - ' + Name AS Label FROM dbo.Shop WHERE IsActive=1 ORDER BY Code;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    DdlShop.Items.Clear();
                    DdlShop.Items.Add(new ListItem("-- select shop --", ""));
                    while (r.Read())
                        DdlShop.Items.Add(new ListItem(Convert.ToString(r["Label"]), Convert.ToString(r["ShopId"])));
                }
            }
        }

        private void BindGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT s.ShopId, s.Code, s.Name, ds.Prefix, ds.LastNumber
                FROM dbo.Shop s
                LEFT JOIN dbo.DocSequence ds ON ds.ShopId = s.ShopId
                WHERE (@q IS NULL OR @q = '' OR s.Code LIKE '%' + @q + '%' OR s.Name LIKE '%' + @q + '%')
                ORDER BY s.Code;", con))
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
        {
            GV.PageIndex = 0;
            BindGrid();
            JsRefresh();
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
                int shopId = Convert.ToInt32(GV.DataKeys[i].Value);
                LoadByShopId(shopId);
            }
        }

        private void LoadByShopId(int shopId)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT ShopId, Prefix, LastNumber FROM dbo.DocSequence WHERE ShopId=@id", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@id", shopId);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    HfShopId.Value = Convert.ToString(shopId);
                    DdlShop.SelectedValue = Convert.ToString(shopId);
                    if (r.Read())
                    {
                        TxtPrefix.Text = Convert.ToString(r["Prefix"]);
                        TxtLastNumber.Text = Convert.ToString(r["LastNumber"]);
                    }
                    else
                    {
                        TxtPrefix.Text = "";
                        TxtLastNumber.Text = "0";
                    }
                }
            }
            JsRefresh();
        }

        protected void BtnNew_Click(object sender, EventArgs e)
        {
            HfShopId.Value = "";
            DdlShop.SelectedIndex = 0;
            TxtPrefix.Text = "";
            TxtLastNumber.Text = "0";
            JsRefresh();
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { JsRefresh(); return; }

            int shopId;
            if (!int.TryParse(string.IsNullOrEmpty(HfShopId.Value) ? DdlShop.SelectedValue : HfShopId.Value, out shopId))
            {
                Toast("Select a shop.");
                return;
            }

            // Upsert by ShopId (PK)
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
MERGE dbo.DocSequence AS t
USING (SELECT @ShopId AS ShopId) AS s
ON (t.ShopId=s.ShopId)
WHEN MATCHED THEN UPDATE SET Prefix=@Prefix, LastNumber=@Last
WHEN NOT MATCHED THEN INSERT (ShopId, Prefix, LastNumber) VALUES (@ShopId, @Prefix, @Last);", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@ShopId", shopId);
                    cmd.Parameters.AddWithValue("@Prefix", TxtPrefix.Text.Trim());
                    cmd.Parameters.AddWithValue("@Last", Convert.ToInt32(string.IsNullOrWhiteSpace(TxtLastNumber.Text) ? "0" : TxtLastNumber.Text));
                    cmd.ExecuteNonQuery();
                }
                Toast("Saved.");
                BindGrid();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                    Toast("Duplicate: this shop already has a sequence.");
                else
                    Toast("Error: " + ex.Message);
            }
            JsRefresh();
        }

        protected void BtnDelete_Click(object sender, EventArgs e)
        {
            int shopId;
            if (!int.TryParse(HfShopId.Value, out shopId))
            {
                Toast("Select a record first.");
                return;
            }

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.DocSequence WHERE ShopId=@id", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@id", shopId);
                    int n = cmd.ExecuteNonQuery();
                    if (n > 0) Toast("Deleted."); else Toast("Nothing deleted.");
                }
                BtnNew_Click(null, null);
                BindGrid();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547)
                    Toast("Cannot delete: referenced by other records.");
                else
                    Toast("Error: " + ex.Message);
            }
            JsRefresh();
        }
    }
}
