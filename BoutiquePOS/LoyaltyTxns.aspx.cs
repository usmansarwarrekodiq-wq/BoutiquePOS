using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using BoutiquePOS.Data; // Db.GetConnection(), Db.EnsureOpen(con)

namespace BoutiquePOS
{
    public partial class LoyaltyTxns : Page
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
                BindAccounts();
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

        private void BindAccounts()
        {
            ddlAccount.Items.Clear();
            ddlAccount.Items.Add(new System.Web.UI.WebControls.ListItem("-- Select Account --", ""));

            if (string.IsNullOrEmpty(ddlCustomer.SelectedValue))
                return;

            int customerId = Convert.ToInt32(ddlCustomer.SelectedValue);
            int shopId;
            bool hasShop = int.TryParse(ddlShop.SelectedValue, out shopId);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT a.LoyaltyAccountId,
       (c.FirstName + ' ' + c.LastName + 
        ' — ' + ISNULL(s.Name,'Global') + 
        CASE WHEN t.Name IS NULL THEN '' ELSE ' / ' + t.Name END) AS Display
FROM dbo.LoyaltyAccount a
JOIN dbo.Customer c ON c.CustomerId=a.CustomerId
LEFT JOIN dbo.Shop s ON s.ShopId=a.ShopId
LEFT JOIN dbo.LoyaltyTier t ON t.LoyaltyTierId=a.TierId
WHERE a.CustomerId=@CustomerId
  AND ((@hasShop=0 AND a.ShopId IS NULL) OR (@hasShop=1 AND (a.ShopId=@ShopId OR a.ShopId IS NULL)))
ORDER BY s.Name, t.Name;", con))
            {
                cmd.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
                cmd.Parameters.Add("@hasShop", SqlDbType.Bit).Value = hasShop ? 1 : 0;
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = hasShop ? (object)shopId : DBNull.Value;

                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        ddlAccount.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(r["Display"]), Convert.ToString(r["LoyaltyAccountId"])
                        ));
                    }
                }
            }
        }

        protected void ddlCustomer_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindAccounts();
            MUpdateTextFields();
        }

        protected void ddlShop_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindAccounts();
            MUpdateTextFields();
        }

        private void BindGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT x.LoyaltyTxnId,
       (c.FirstName + ' ' + c.LastName) AS CustomerName,
       s.Name AS ShopName,
       x.PointsDelta,
       x.Reason,
       x.CreatedAtUtc,
       x.RefTable,
       x.RefId
FROM dbo.LoyaltyTxn x
JOIN dbo.LoyaltyAccount a ON a.LoyaltyAccountId=x.LoyaltyAccountId
JOIN dbo.Customer c ON c.CustomerId = a.CustomerId
LEFT JOIN dbo.Shop s ON s.ShopId = a.ShopId
WHERE (@q IS NULL OR @q='' OR
      c.FirstName LIKE @like OR c.LastName LIKE @like OR ISNULL(s.Name,'') LIKE @like OR x.Reason LIKE @like)
ORDER BY x.LoyaltyTxnId DESC;", con))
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
            long id = Convert.ToInt64(gv.SelectedDataKey.Value);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT x.LoyaltyTxnId, x.LoyaltyAccountId, x.PointsDelta, x.Reason, x.RefTable, x.RefId
FROM dbo.LoyaltyTxn x
WHERE x.LoyaltyTxnId=@Id;", con))
            {
                cmd.Parameters.Add("@Id", SqlDbType.BigInt).Value = id;
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        hfTxnId.Value = Convert.ToString(r["LoyaltyTxnId"]);
                        hfAccountId.Value = Convert.ToString(r["LoyaltyAccountId"]);

                        // Try to position customer/shop/account dropdowns to match the selected txn
                        int acctId = Convert.ToInt32(r["LoyaltyAccountId"]);
                        PositionSelectorsForAccount(acctId);

                        // Show fields (Points left blank on purpose to avoid accidental double posting)
                        txtReason.Text = Convert.ToString(r["Reason"]);
                        txtRefTable.Text = r["RefTable"] == DBNull.Value ? "" : Convert.ToString(r["RefTable"]);
                        txtRefId.Text = r["RefId"] == DBNull.Value ? "" : Convert.ToString(r["RefId"]);
                        lblMsg.Text = "";
                    }
                }
            }
            Toast("Loaded transaction. Enter points only when adding or redeeming.");
            MUpdateTextFields();
        }

        private void PositionSelectorsForAccount(int acctId)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT a.CustomerId, a.ShopId
FROM dbo.LoyaltyAccount a
WHERE a.LoyaltyAccountId=@Id;", con))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = acctId;
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        string custId = Convert.ToString(r["CustomerId"]);
                        if (ddlCustomer.Items.FindByValue(custId) != null) ddlCustomer.SelectedValue = custId;

                        string shopId = r["ShopId"] == DBNull.Value ? "" : Convert.ToString(r["ShopId"]);
                        if (ddlShop.Items.FindByValue(shopId) != null) ddlShop.SelectedValue = shopId;
                    }
                }
            }
            BindAccounts();
            string acct = acctId.ToString();
            if (ddlAccount.Items.FindByValue(acct) != null) ddlAccount.SelectedValue = acct;
        }

        protected void btnNew_Click(object sender, EventArgs e)
        {
            ClearForm();
            Toast("Ready for a new transaction.");
            MUpdateTextFields();
        }

        protected void btnAdd_Click(object sender, EventArgs e)
        {
            if (!ValidateEntry()) return;
            decimal points = ParsePoints();
            if (points <= 0) { lblMsg.Text = "Points must be > 0."; return; }
            ApplyPoints(isRedeem: false, points: points);
        }

        protected void btnRedeem_Click(object sender, EventArgs e)
        {
            if (!ValidateEntry()) return;
            decimal points = ParsePoints();
            if (points <= 0) { lblMsg.Text = "Points must be > 0."; return; }
            ApplyPoints(isRedeem: true, points: points);
        }

        private bool ValidateEntry()
        {
            if (!Page.IsValid) return false;
            if (string.IsNullOrEmpty(ddlCustomer.SelectedValue)) { lblMsg.Text = "Customer is required."; return false; }
            if (string.IsNullOrEmpty(ddlAccount.SelectedValue)) { lblMsg.Text = "Loyalty Account is required."; return false; }
            if (string.IsNullOrEmpty(txtReason.Text)) { lblMsg.Text = "Reason is required."; return false; }
            decimal tmp;
            if (!decimal.TryParse((txtPoints.Text ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out tmp))
            {
                lblMsg.Text = "Invalid Points."; return false;
            }
            return true;
        }

        private decimal ParsePoints()
        {
            decimal v;
            decimal.TryParse((txtPoints.Text ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out v);
            return v;
        }

        private void ApplyPoints(bool isRedeem, decimal points)
        {
            int customerId = Convert.ToInt32(ddlCustomer.SelectedValue);

            int? shopId = null;
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                shopId = Convert.ToInt32(ddlShop.SelectedValue);

            string reason = (txtReason.Text ?? "").Trim();
            string refTable = (txtRefTable.Text ?? "").Trim();
            int? refId = null;
            if (!string.IsNullOrEmpty((txtRefId.Text ?? "").Trim()))
                refId = Convert.ToInt32(txtRefId.Text.Trim());

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(isRedeem ? "dbo.spLoyalty_Redeem" : "dbo.spLoyalty_Add", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
                    if (shopId.HasValue)
                        cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId.Value;
                    else
                        cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = DBNull.Value;
                    cmd.Parameters.Add("@Points", SqlDbType.Decimal).Value = points;
                    cmd.Parameters.Add("@Reason", SqlDbType.NVarChar, 120).Value = reason;
                    if (string.IsNullOrEmpty(refTable))
                        cmd.Parameters.Add("@RefTable", SqlDbType.NVarChar, 50).Value = DBNull.Value;
                    else
                        cmd.Parameters.Add("@RefTable", SqlDbType.NVarChar, 50).Value = refTable;
                    if (refId.HasValue)
                        cmd.Parameters.Add("@RefId", SqlDbType.Int).Value = refId.Value;
                    else
                        cmd.Parameters.Add("@RefId", SqlDbType.Int).Value = DBNull.Value;

                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }

                Toast(isRedeem ? "Redeemed points." : "Added points.");
                ClearForm();
                BindGrid();
                BindAccounts(); // in case account was created by spLoyalty_Add
                MUpdateTextFields();
            }
            catch (SqlException ex)
            {
                // spLoyalty_Redeem throws: 50040 (no account), 50041 (insufficient points)
                if (ex.Number == 50040)
                {
                    lblMsg.Text = "Loyalty account not found for this Customer/Shop.";
                    return;
                }
                if (ex.Number == 50041)
                {
                    lblMsg.Text = "Insufficient loyalty points.";
                    return;
                }
                throw;
            }
        }

        protected void btnDelete_Click(object sender, EventArgs e)
        {
            long txnId;
            if (!long.TryParse(hfTxnId.Value, out txnId) || txnId == 0)
            {
                lblMsg.Text = "Select a transaction first.";
                return;
            }

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand("", con))
                {
                    Db.EnsureOpen(con);
                    SqlTransaction tx = con.BeginTransaction();
                    cmd.Transaction = tx;

                    // Get account + delta
                    cmd.CommandText = "SELECT LoyaltyAccountId, PointsDelta FROM dbo.LoyaltyTxn WHERE LoyaltyTxnId=@Id;";
                    cmd.Parameters.Clear();
                    cmd.Parameters.Add("@Id", SqlDbType.BigInt).Value = txnId;
                    int acctId = 0; decimal delta = 0;
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            acctId = Convert.ToInt32(r["LoyaltyAccountId"]);
                            delta = Convert.ToDecimal(r["PointsDelta"]);
                        }
                        else
                        {
                            tx.Rollback();
                            lblMsg.Text = "Transaction not found.";
                            return;
                        }
                    }

                    // Reverse balance impact
                    cmd.CommandText = "UPDATE dbo.LoyaltyAccount SET PointsBalance = PointsBalance - @Delta WHERE LoyaltyAccountId=@AcctId;";
                    cmd.Parameters.Clear();
                    cmd.Parameters.Add("@Delta", SqlDbType.Decimal).Value = delta;
                    cmd.Parameters.Add("@AcctId", SqlDbType.Int).Value = acctId;
                    cmd.ExecuteNonQuery();

                    // Delete transaction
                    cmd.CommandText = "DELETE FROM dbo.LoyaltyTxn WHERE LoyaltyTxnId=@Id;";
                    cmd.Parameters.Clear();
                    cmd.Parameters.Add("@Id", SqlDbType.BigInt).Value = txnId;
                    cmd.ExecuteNonQuery();

                    tx.Commit();
                }

                Toast("Transaction deleted and balance adjusted.");
                ClearForm();
                BindGrid();
                MUpdateTextFields();
            }
            catch (SqlException)
            {
                // In case of unexpected FK in future
                lblMsg.Text = "Cannot delete this transaction.";
                return;
            }
        }

        private void ClearForm()
        {
            hfTxnId.Value = "0";
            hfAccountId.Value = "0";
            if (ddlCustomer.Items.Count > 0) ddlCustomer.SelectedIndex = 0;
            if (ddlShop.Items.Count > 0) ddlShop.SelectedIndex = 0;
            BindAccounts();
            if (ddlAccount.Items.Count > 0) ddlAccount.SelectedIndex = 0;
            txtPoints.Text = "";
            txtReason.Text = "";
            txtRefTable.Text = "";
            txtRefId.Text = "";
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
