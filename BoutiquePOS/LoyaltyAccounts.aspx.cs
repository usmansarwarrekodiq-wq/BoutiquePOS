using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using BoutiquePOS.Data; // Db.GetConnection(), Db.EnsureOpen(con)

namespace BoutiquePOS
{
    public partial class LoyaltyAccounts : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindCustomers();
                BindShops();
                BindTiers(); // initial: global tiers only
                BindGrid();
                MUpdateTextFields();
            }
        }

        private void BindCustomers()
        {
            ddlCustomer.Items.Clear();
            ddlCustomer.Items.Add(new System.Web.UI.WebControls.ListItem("-- Select Customer --", ""));
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 500 CustomerId,
       (FirstName + ' ' + LastName + 
        CASE WHEN Email IS NULL THEN '' ELSE ' (' + Email + ')' END) AS Display
FROM dbo.Customer
WHERE IsActive=1
ORDER BY FirstName, LastName;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        ddlCustomer.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(r["Display"]), Convert.ToString(r["CustomerId"])
                        ));
                    }
                }
            }
        }

        private void BindShops()
        {
            ddlShop.Items.Clear();
            ddlShop.Items.Add(new System.Web.UI.WebControls.ListItem("-- Global --", "")); // nullable
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT ShopId, Name FROM dbo.Shop WHERE IsActive=1 ORDER BY Name;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        ddlShop.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(r["Name"]), Convert.ToString(r["ShopId"])
                        ));
                    }
                }
            }
        }

        private void BindTiers()
        {
            ddlTier.Items.Clear();
            ddlTier.Items.Add(new System.Web.UI.WebControls.ListItem("-- None --", "")); // nullable

            int shopId;
            bool hasShop = int.TryParse(ddlShop.SelectedValue, out shopId);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT t.LoyaltyTierId, 
       (CASE WHEN s.Name IS NULL THEN '' ELSE s.Name + ' - ' END) + t.Name AS Display
FROM dbo.LoyaltyTier t
LEFT JOIN dbo.Shop s ON s.ShopId = t.ShopId
WHERE (@hasShop=0 AND t.ShopId IS NULL)
   OR (@hasShop=1 AND (t.ShopId=@ShopId OR t.ShopId IS NULL))
ORDER BY s.Name, t.Name;", con))
            {
                cmd.Parameters.Add("@hasShop", SqlDbType.Bit).Value = hasShop ? 1 : 0;
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = hasShop ? (object)shopId : DBNull.Value;

                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        ddlTier.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(r["Display"]), Convert.ToString(r["LoyaltyTierId"])
                        ));
                    }
                }
            }
        }

        protected void ddlShop_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindTiers();
            MUpdateTextFields();
        }

        private void BindGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT a.LoyaltyAccountId,
       (c.FirstName + ' ' + c.LastName) AS CustomerName,
       s.Name AS ShopName,
       t.Name AS TierName,
       a.PointsBalance
FROM dbo.LoyaltyAccount a
JOIN dbo.Customer c ON c.CustomerId = a.CustomerId
LEFT JOIN dbo.Shop s ON s.ShopId = a.ShopId
LEFT JOIN dbo.LoyaltyTier t ON t.LoyaltyTierId = a.TierId
WHERE (@q IS NULL OR @q='' OR
      c.FirstName LIKE @like OR c.LastName LIKE @like OR ISNULL(s.Name,'') LIKE @like OR ISNULL(t.Name,'') LIKE @like)
ORDER BY a.LoyaltyAccountId DESC;", con))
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
SELECT LoyaltyAccountId, CustomerId, ShopId, PointsBalance, TierId
FROM dbo.LoyaltyAccount
WHERE LoyaltyAccountId=@Id;", con))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        hfId.Value = Convert.ToString(r["LoyaltyAccountId"]);

                        string custId = Convert.ToString(r["CustomerId"]);
                        if (ddlCustomer.Items.FindByValue(custId) != null) ddlCustomer.SelectedValue = custId;

                        string shopId = r["ShopId"] == DBNull.Value ? "" : Convert.ToString(r["ShopId"]);
                        if (ddlShop.Items.FindByValue(shopId) != null) ddlShop.SelectedValue = shopId;

                        // refresh tiers based on selected shop
                        BindTiers();

                        string tierId = r["TierId"] == DBNull.Value ? "" : Convert.ToString(r["TierId"]);
                        if (ddlTier.Items.FindByValue(tierId) != null) ddlTier.SelectedValue = tierId;

                        txtPoints.Text = Convert.ToDecimal(r["PointsBalance"]).ToString("0.####", CultureInfo.InvariantCulture);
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
            Toast("Ready for a new loyalty account.");
            MUpdateTextFields();
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            int id = 0;
            int.TryParse(hfId.Value, out id);

            if (string.IsNullOrEmpty(ddlCustomer.SelectedValue))
            {
                lblMsg.Text = "Customer is required.";
                return;
            }

            int customerId = Convert.ToInt32(ddlCustomer.SelectedValue);

            int? shopId = null;
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                shopId = Convert.ToInt32(ddlShop.SelectedValue);

            int? tierId = null;
            if (!string.IsNullOrEmpty(ddlTier.SelectedValue))
                tierId = Convert.ToInt32(ddlTier.SelectedValue);

            decimal points;
            if (!decimal.TryParse((txtPoints.Text ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out points))
            {
                lblMsg.Text = "Invalid PointsBalance.";
                return;
            }

            if (id == 0)
                InsertAccount(customerId, shopId, points, tierId);
            else
                UpdateAccount(id, customerId, shopId, points, tierId);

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
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LoyaltyAccount WHERE LoyaltyAccountId=@Id;", con))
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
                    lblMsg.Text = "Cannot delete: this account is in use.";
                    return;
                }
                throw;
            }
        }

        private void InsertAccount(int customerId, int? shopId, decimal points, int? tierId)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.LoyaltyAccount (CustomerId, ShopId, PointsBalance, TierId)
VALUES (@CustomerId, @ShopId, @PointsBalance, @TierId);", con))
                {
                    cmd.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;

                    if (shopId.HasValue)
                        cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId.Value;
                    else
                        cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = DBNull.Value;

                    cmd.Parameters.Add("@PointsBalance", SqlDbType.Decimal).Value = points;

                    if (tierId.HasValue)
                        cmd.Parameters.Add("@TierId", SqlDbType.Int).Value = tierId.Value;
                    else
                        cmd.Parameters.Add("@TierId", SqlDbType.Int).Value = DBNull.Value;

                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }
                Toast("Account created.");
                ClearForm();
            }
            catch (SqlException ex)
            {
                // Unique(CustomerId, ShopId)
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    lblMsg.Text = "Duplicate account for this Customer + Shop.";
                    return;
                }
                throw;
            }
        }

        private void UpdateAccount(int id, int customerId, int? shopId, decimal points, int? tierId)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.LoyaltyAccount
SET CustomerId=@CustomerId, ShopId=@ShopId, PointsBalance=@PointsBalance, TierId=@TierId
WHERE LoyaltyAccountId=@Id;", con))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    cmd.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;

                    if (shopId.HasValue)
                        cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId.Value;
                    else
                        cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = DBNull.Value;

                    cmd.Parameters.Add("@PointsBalance", SqlDbType.Decimal).Value = points;

                    if (tierId.HasValue)
                        cmd.Parameters.Add("@TierId", SqlDbType.Int).Value = tierId.Value;
                    else
                        cmd.Parameters.Add("@TierId", SqlDbType.Int).Value = DBNull.Value;

                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }
                Toast("Account updated.");
                ClearForm();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    lblMsg.Text = "Duplicate account for this Customer + Shop.";
                    return;
                }
                throw;
            }
        }

        private void ClearForm()
        {
            hfId.Value = "0";
            if (ddlCustomer.Items.Count > 0) ddlCustomer.SelectedIndex = 0;
            if (ddlShop.Items.Count > 0) ddlShop.SelectedIndex = 0;
            BindTiers();
            if (ddlTier.Items.Count > 0) ddlTier.SelectedIndex = 0;
            txtPoints.Text = "";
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
