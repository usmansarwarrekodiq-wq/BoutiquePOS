using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using BoutiquePOS.Data; // Db.GetConnection(), Db.EnsureOpen(con)

namespace BoutiquePOS
{
    public partial class LoyaltyTiers : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            // WebForms validators (no unobtrusive jQuery mapping guaranteed)
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindShops();
                BindGrid();
                MUpdateTextFields();
            }
        }

        private void BindShops()
        {
            ddlShop.Items.Clear();
            ddlShop.Items.Add(new System.Web.UI.WebControls.ListItem("-- Any --", "")); // nullable
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT ShopId, Name FROM dbo.Shop WHERE IsActive=1 ORDER BY Name;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        ddlShop.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(r["Name"]),
                            Convert.ToString(r["ShopId"])
                        ));
                    }
                }
            }
        }

        private void BindGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT t.LoyaltyTierId, s.Name AS ShopName, t.Code, t.Name, t.PointRate, t.MinSpend
FROM dbo.LoyaltyTier t
LEFT JOIN dbo.Shop s ON s.ShopId = t.ShopId
WHERE (@q IS NULL OR @q='' OR
       (s.Name LIKE @like OR t.Code LIKE @like OR t.Name LIKE @like))
ORDER BY t.LoyaltyTierId DESC;", con))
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
SELECT LoyaltyTierId, ShopId, Code, Name, PointRate, MinSpend
FROM dbo.LoyaltyTier
WHERE LoyaltyTierId=@id;", con))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        hfId.Value = Convert.ToString(r["LoyaltyTierId"]);
                        string shopId = r["ShopId"] == DBNull.Value ? "" : Convert.ToString(r["ShopId"]);
                        if (ddlShop.Items.FindByValue(shopId) != null) ddlShop.SelectedValue = shopId;
                        txtCode.Text = Convert.ToString(r["Code"]);
                        txtName.Text = Convert.ToString(r["Name"]);
                        txtPointRate.Text = Convert.ToDecimal(r["PointRate"]).ToString("0.######", CultureInfo.InvariantCulture);
                        txtMinSpend.Text = r["MinSpend"] == DBNull.Value
                            ? ""
                            : Convert.ToDecimal(r["MinSpend"]).ToString("0.####", CultureInfo.InvariantCulture);
                        lblMsg.Text = "";
                    }
                }
            }
            Toast("Loaded for edit.");
        }

        protected void btnNew_Click(object sender, EventArgs e)
        {
            ClearForm();
            Toast("Ready for a new tier.");
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            int id = 0;
            int.TryParse(hfId.Value, out id);

            int? shopId = null;
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                shopId = Convert.ToInt32(ddlShop.SelectedValue);

            string code = (txtCode.Text ?? "").Trim();
            string name = (txtName.Text ?? "").Trim();

            decimal pointRate;
            if (!decimal.TryParse((txtPointRate.Text ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out pointRate))
            {
                lblMsg.Text = "Invalid PointRate.";
                return;
            }

            decimal? minSpend = null;
            string ms = (txtMinSpend.Text ?? "").Trim();
            if (ms.Length > 0)
            {
                decimal v;
                if (!decimal.TryParse(ms, NumberStyles.Number, CultureInfo.InvariantCulture, out v))
                {
                    lblMsg.Text = "Invalid MinSpend.";
                    return;
                }
                minSpend = v;
            }

            if (id == 0)
                InsertTier(shopId, code, name, pointRate, minSpend);
            else
                UpdateTier(id, shopId, code, name, pointRate, minSpend);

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
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LoyaltyTier WHERE LoyaltyTierId=@Id;", con))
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
                // Friendly FK message if referenced by accounts/txns later
                if (ex.Number == 547)
                {
                    lblMsg.Text = "Cannot delete: this tier is in use.";
                    return;
                }
                throw;
            }
        }

        private void InsertTier(int? shopId, string code, string name, decimal pointRate, decimal? minSpend)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.LoyaltyTier (ShopId, Code, Name, PointRate, MinSpend)
VALUES (@ShopId, @Code, @Name, @PointRate, @MinSpend);", con))
                {
                    if (shopId.HasValue)
                        cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId.Value;
                    else
                        cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = DBNull.Value;

                    cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 40).Value = code;
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 120).Value = name;
                    cmd.Parameters.Add("@PointRate", SqlDbType.Decimal).Value = pointRate;
                    if (minSpend.HasValue)
                        cmd.Parameters.Add("@MinSpend", SqlDbType.Decimal).Value = minSpend.Value;
                    else
                        cmd.Parameters.Add("@MinSpend", SqlDbType.Decimal).Value = DBNull.Value;

                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }
                Toast("Tier created.");
                ClearForm();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    // Unique(Code)
                    lblMsg.Text = "Duplicate Code. Please choose a different Code.";
                    return;
                }
                throw;
            }
        }

        private void UpdateTier(int id, int? shopId, string code, string name, decimal pointRate, decimal? minSpend)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.LoyaltyTier
SET ShopId=@ShopId, Code=@Code, Name=@Name, PointRate=@PointRate, MinSpend=@MinSpend
WHERE LoyaltyTierId=@Id;", con))
                {
                    if (shopId.HasValue)
                        cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId.Value;
                    else
                        cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = DBNull.Value;

                    cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 40).Value = code;
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 120).Value = name;
                    cmd.Parameters.Add("@PointRate", SqlDbType.Decimal).Value = pointRate;
                    if (minSpend.HasValue)
                        cmd.Parameters.Add("@MinSpend", SqlDbType.Decimal).Value = minSpend.Value;
                    else
                        cmd.Parameters.Add("@MinSpend", SqlDbType.Decimal).Value = DBNull.Value;

                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }
                Toast("Tier updated.");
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
            if (ddlShop.Items.Count > 0) ddlShop.SelectedIndex = 0;
            txtCode.Text = "";
            txtName.Text = "";
            txtPointRate.Text = "";
            txtMinSpend.Text = "";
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
