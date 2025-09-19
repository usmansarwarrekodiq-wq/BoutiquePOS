using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class Registers : Page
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
                LoadGrid();
                ChkActive.Checked = true;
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

        private void LoadGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT r.RegisterId, r.Code, r.Name, r.IsActive, s.Name AS ShopName
FROM dbo.Register r JOIN dbo.Shop s ON s.ShopId = r.ShopId
WHERE (@q IS NULL OR @q='' OR r.Code LIKE '%'+@q+'%' OR r.Name LIKE '%'+@q+'%')
ORDER BY r.RegisterId DESC;", con))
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

        protected void GV_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            GV.PageIndex = e.NewPageIndex; LoadGrid();
        }

        protected void GV_SelectedIndexChanged(object sender, EventArgs e)
        {
            int id = Convert.ToInt32(GV.SelectedDataKey.Value);
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT RegisterId, ShopId, Code, Name, IsActive FROM dbo.Register WHERE RegisterId=@id", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HFId.Value = r["RegisterId"].ToString();
                        DdlShop.SelectedValue = r["ShopId"].ToString();
                        TxtCode.Text = Convert.ToString(r["Code"]);
                        TxtName.Text = Convert.ToString(r["Name"]);
                        ChkActive.Checked = Convert.ToBoolean(r["IsActive"]);
                    }
                }
            }
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }

        protected void BtnSearch_Click(object sender, EventArgs e) { LoadGrid(); }

        protected void BtnNew_Click(object sender, EventArgs e)
        {
            HFId.Value = string.Empty;
            if (DdlShop.Items.Count > 0) DdlShop.SelectedIndex = 0;
            TxtCode.Text = string.Empty;
            TxtName.Text = string.Empty;
            ChkActive.Checked = true;
            ScriptManager.RegisterStartupScript(this, GetType(), "mtxt", "M.updateTextFields();", true);
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            int shopId = Convert.ToInt32(DdlShop.SelectedValue);
            string code = TxtCode.Text.Trim();
            string name = TxtName.Text.Trim();
            bool active = ChkActive.Checked;

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);

                if (string.IsNullOrEmpty(HFId.Value))
                {
                    using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.Register (ShopId, Code, Name, IsActive)
VALUES (@shop,@code,@name,@active);", con))
                    {
                        cmd.Parameters.Add("@shop", SqlDbType.Int).Value = shopId;
                        cmd.Parameters.Add("@code", SqlDbType.NVarChar, 20).Value = code;
                        cmd.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = name;
                        cmd.Parameters.Add("@active", SqlDbType.Bit).Value = active;
                        try { cmd.ExecuteNonQuery(); Toast("Saved."); }
                        catch (SqlException ex) { HandleSqlException(ex); }
                    }
                }
                else
                {
                    using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.Register SET ShopId=@shop, Code=@code, Name=@name, IsActive=@active
WHERE RegisterId=@id;", con))
                    {
                        cmd.Parameters.Add("@shop", SqlDbType.Int).Value = shopId;
                        cmd.Parameters.Add("@code", SqlDbType.NVarChar, 20).Value = code;
                        cmd.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = name;
                        cmd.Parameters.Add("@active", SqlDbType.Bit).Value = active;
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);
                        try { cmd.ExecuteNonQuery(); Toast("Updated."); }
                        catch (SqlException ex) { HandleSqlException(ex); }
                    }
                }
            }

            LoadGrid();
        }

        protected void BtnDelete_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(HFId.Value)) { Toast("Select a row first."); return; }

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Register WHERE RegisterId=@id", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = Convert.ToInt32(HFId.Value);
                try { cmd.ExecuteNonQuery(); BtnNew_Click(null, null); Toast("Deleted."); }
                catch (SqlException ex)
                {
                    if (ex.Number == 547) Toast("Can't delete: in use by other records.");
                    else throw;
                }
            }
            LoadGrid();
        }

        private void Toast(string msg)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), Guid.NewGuid().ToString(), "M.toast({html:'" + Server.HtmlEncode(msg) + "'});", true);
        }
        private void HandleSqlException(SqlException ex)
        {
            if (ex.Number == 2627 || ex.Number == 2601)
                Toast("Duplicate value violates a unique constraint (Shop+Code must be unique).");
            else
                throw ex;
        }
    }
}
