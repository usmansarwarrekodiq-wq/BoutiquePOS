using BoutiquePOS.Data;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;

namespace BoutiquePOS
{
    public partial class TaxRates : System.Web.UI.Page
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
                chkIsActive.Checked = true;
            }
        }

        private void LoadShops()
        {
            ddlShop.Items.Clear();
            ddlShop.Items.Add(new System.Web.UI.WebControls.ListItem("-- Select Shop --", ""));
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
SELECT tr.TaxRateId, s.Name AS ShopName, tr.Name, tr.RatePercent, tr.IsActive
FROM dbo.TaxRate tr
JOIN dbo.Shop s ON s.ShopId = tr.ShopId
WHERE (@q IS NULL OR @q = '' OR
      (s.Name LIKE @like OR tr.Name LIKE @like))
ORDER BY tr.TaxRateId DESC;", con))
            {
                string q = txtSearch.Text != null ? txtSearch.Text.Trim() : "";
                cmd.Parameters.AddWithValue("@q", (object)q ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@like", "%" + (q ?? "") + "%");

                Db.EnsureOpen(con);
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    DataTable dt = new DataTable();
                    dt.Load(rdr);
                    gv.DataSource = dt;
                    gv.DataBind();
                }
            }
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            gv.PageIndex = 0;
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
SELECT TaxRateId, ShopId, Name, RatePercent, IsActive
FROM dbo.TaxRate
WHERE TaxRateId=@id;", con))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        hfId.Value = r["TaxRateId"].ToString();
                        string shopId = Convert.ToString(r["ShopId"]);
                        if (ddlShop.Items.FindByValue(shopId) != null)
                            ddlShop.SelectedValue = shopId;
                        txtName.Text = Convert.ToString(r["Name"]);
                        txtRate.Text = Convert.ToDecimal(r["RatePercent"]).ToString("0.####", CultureInfo.InvariantCulture);
                        chkIsActive.Checked = Convert.ToBoolean(r["IsActive"]);
                        lblMsg.Text = "";
                    }
                }
            }

            Toast("Loaded for edit.");
        }

        protected void btnNew_Click(object sender, EventArgs e)
        {
            ClearForm();
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            int shopId;
            if (!int.TryParse(ddlShop.SelectedValue, out shopId))
            {
                Toast("Please select a shop.");
                return;
            }

            string name = (txtName.Text ?? "").Trim();
            decimal rate;
            if (!decimal.TryParse((txtRate.Text ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out rate))
            {
                Toast("RatePercent is invalid.");
                return;
            }
            bool active = chkIsActive.Checked;

            int id;
            if (int.TryParse(hfId.Value, out id) && id > 0)
            {
                UpdateTaxRate(id, shopId, name, rate, active);
            }
            else
            {
                CreateTaxRate(shopId, name, rate, active);
            }

            BindGrid();
        }

        private void CreateTaxRate(int shopId, string name, decimal rate, bool active)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.TaxRate (ShopId, Name, RatePercent, IsActive)
VALUES (@ShopId, @Name, @RatePercent, @IsActive);", con))
                {
                    cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId;
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 80).Value = name;
                    cmd.Parameters.Add("@RatePercent", SqlDbType.Decimal).Value = rate;
                    cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = active;

                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }

                Toast("Tax rate created.");
                ClearForm();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    Toast("Duplicate: this shop already has a tax rate with that name.");
                }
                else
                {
                    Toast("Error: " + ex.Message);
                }
            }
        }

        private void UpdateTaxRate(int id, int shopId, string name, decimal rate, bool active)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.TaxRate
SET ShopId=@ShopId, Name=@Name, RatePercent=@RatePercent, IsActive=@IsActive
WHERE TaxRateId=@Id;", con))
                {
                    cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId;
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 80).Value = name;
                    cmd.Parameters.Add("@RatePercent", SqlDbType.Decimal).Value = rate;
                    cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = active;
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }

                Toast("Tax rate updated.");
                ClearForm();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    Toast("Duplicate: this shop already has a tax rate with that name.");
                }
                else
                {
                    Toast("Error: " + ex.Message);
                }
            }
        }

        protected void btnDelete_Click(object sender, EventArgs e)
        {
            int id;
            if (!int.TryParse(hfId.Value, out id) || id <= 0)
            {
                Toast("Select a row to delete.");
                return;
            }

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.TaxRate WHERE TaxRateId=@Id;", con))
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
                if (ex.Number == 547)
                {
                    Toast("Cannot delete: this tax rate is referenced by other records.");
                }
                else
                {
                    Toast("Error: " + ex.Message);
                }
            }
        }

        private void ClearForm()
        {
            hfId.Value = "";
            if (ddlShop.Items.Count > 0) ddlShop.SelectedIndex = 0;
            txtName.Text = "";
            txtRate.Text = "";
            chkIsActive.Checked = true;
            lblMsg.Text = "";
        }

        private void Toast(string message)
        {
            string safe = (message ?? "").Replace("\\", "\\\\").Replace("'", "\\'");
            string js = "try{M&&M.toast&&M.toast({html:'" + safe + "'});}catch(_){ }";
            ScriptManager.RegisterStartupScript(this, GetType(), "toast" + DateTime.UtcNow.Ticks, js, true);
        }
    }
}
