using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using BoutiquePOS.Data; // Db.GetConnection(), Db.EnsureOpen(con)

namespace BoutiquePOS
{
    public partial class CustomerGroupMembers : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindGroups();
                BindCustomers();
                BindGrid();
                MUpdateTextFields();
            }
        }

        private void BindGroups()
        {
            ddlGroup.Items.Clear();
            ddlGroup.Items.Add(new System.Web.UI.WebControls.ListItem("-- Select Group --", ""));
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"SELECT CustomerGroupId, Name FROM dbo.CustomerGroup ORDER BY Name;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        ddlGroup.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(r["Name"]), Convert.ToString(r["CustomerGroupId"])
                        ));
                    }
                }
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

        private void BindGrid()
        {
            if (string.IsNullOrEmpty(ddlGroup.SelectedValue))
            {
                gv.DataSource = null;
                gv.DataBind();
                return;
            }

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT c.CustomerId,
       (c.FirstName + ' ' + c.LastName) AS CustomerName,
       c.Email,
       c.Phone
FROM dbo.CustomerGroupMember gm
JOIN dbo.Customer c ON c.CustomerId = gm.CustomerId
WHERE gm.CustomerGroupId = @GroupId
  AND (@q IS NULL OR @q='' OR
       c.FirstName LIKE @like OR c.LastName LIKE @like OR ISNULL(c.Email,'') LIKE @like)
ORDER BY c.FirstName, c.LastName;", con))
            {
                string q = txtSearch.Text != null ? txtSearch.Text.Trim() : "";
                cmd.Parameters.AddWithValue("@GroupId", Convert.ToInt32(ddlGroup.SelectedValue));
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

        protected void ddlGroup_SelectedIndexChanged(object sender, EventArgs e)
        {
            hfSelectedCustomerId.Value = "0";
            BindGrid();
            MUpdateTextFields();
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
            string customerId = Convert.ToString(gv.SelectedDataKey.Value);
            hfSelectedCustomerId.Value = customerId;

            // Try to select the customer in dropdown too
            if (ddlCustomer.Items.FindByValue(customerId) != null)
                ddlCustomer.SelectedValue = customerId;

            lblMsg.Text = "";
            Toast("Customer selected.");
            MUpdateTextFields();
        }

        protected void btnAdd_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            if (string.IsNullOrEmpty(ddlGroup.SelectedValue))
            {
                lblMsg.Text = "Select a group.";
                return;
            }
            if (string.IsNullOrEmpty(ddlCustomer.SelectedValue))
            {
                lblMsg.Text = "Select a customer.";
                return;
            }

            int groupId = Convert.ToInt32(ddlGroup.SelectedValue);
            int customerId = Convert.ToInt32(ddlCustomer.SelectedValue);

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.CustomerGroupMember (CustomerId, CustomerGroupId)
VALUES (@CustomerId, @GroupId);", con))
                {
                    cmd.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
                    cmd.Parameters.Add("@GroupId", SqlDbType.Int).Value = groupId;

                    Db.EnsureOpen(con);
                    cmd.ExecuteNonQuery();
                }
                Toast("Member added.");
                hfSelectedCustomerId.Value = "0";
                BindGrid();
                MUpdateTextFields();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    lblMsg.Text = "This customer is already in the group.";
                    return;
                }
                if (ex.Number == 547)
                {
                    lblMsg.Text = "Cannot add: customer or group does not exist.";
                    return;
                }
                throw;
            }
        }

        protected void btnRemove_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(ddlGroup.SelectedValue))
            {
                lblMsg.Text = "Select a group.";
                return;
            }

            // Prefer selected grid row; otherwise use dropdown
            int groupId = Convert.ToInt32(ddlGroup.SelectedValue);
            int customerId = 0;

            if (!string.IsNullOrEmpty(hfSelectedCustomerId.Value))
                int.TryParse(hfSelectedCustomerId.Value, out customerId);

            if (customerId == 0 && !string.IsNullOrEmpty(ddlCustomer.SelectedValue))
                customerId = Convert.ToInt32(ddlCustomer.SelectedValue);

            if (customerId == 0)
            {
                lblMsg.Text = "Select a member to remove (grid or dropdown).";
                return;
            }

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
DELETE FROM dbo.CustomerGroupMember
WHERE CustomerId=@CustomerId AND CustomerGroupId=@GroupId;", con))
                {
                    cmd.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
                    cmd.Parameters.Add("@GroupId", SqlDbType.Int).Value = groupId;

                    Db.EnsureOpen(con);
                    int n = cmd.ExecuteNonQuery();
                    if (n == 0)
                    {
                        lblMsg.Text = "Membership not found.";
                        return;
                    }
                }
                Toast("Member removed.");
                hfSelectedCustomerId.Value = "0";
                BindGrid();
                MUpdateTextFields();
            }
            catch (SqlException)
            {
                lblMsg.Text = "Unable to remove this member.";
                return;
            }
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
