using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using BoutiquePOS.Data; // Adjust to your actual data namespace

namespace BoutiquePOS.Web
{
    public partial class Products : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindTaxRates();
                BindGrid();
                chkIsActive.Checked = true;
            }
        }

        private void BindTaxRates()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT TaxRateId, Name FROM dbo.TaxRate WHERE IsActive=1 ORDER BY Name", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    ddlDefaultTaxRateId.Items.Clear();
                    ddlDefaultTaxRateId.Items.Add(new System.Web.UI.WebControls.ListItem("-- None --", ""));
                    while (rd.Read())
                    {
                        ddlDefaultTaxRateId.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(rd["Name"]),
                            Convert.ToString(rd["TaxRateId"])));
                    }
                }
            }
        }

        private void BindGrid()
        {
            string q = txtSearch.Text.Trim();

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT p.ProductId, p.SKU, p.Name, p.Brand,
       ISNULL(tr.Name,'') AS DefaultTax, p.IsActive
FROM dbo.Product p
LEFT JOIN dbo.TaxRate tr ON tr.TaxRateId = p.DefaultTaxRateId
WHERE (@q='' OR p.SKU LIKE @like OR p.Name LIKE @like)
ORDER BY p.ProductId DESC
", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@q", q);
                cmd.Parameters.AddWithValue("@like", "%" + q + "%");
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    gvProducts.DataSource = dt;
                    gvProducts.DataBind();
                }
            }
        }

        protected void txtSearch_TextChanged(object sender, EventArgs e)
        {
            BindGrid();
        }

        protected void gvProducts_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            gvProducts.PageIndex = e.NewPageIndex;
            BindGrid();
        }

        protected void gvProducts_RowCommand(object sender, System.Web.UI.WebControls.GridViewCommandEventArgs e)
        {
            if (e.CommandName == "selectRow")
            {
                int rowIndex = Convert.ToInt32(e.CommandArgument);
                int productId = Convert.ToInt32(gvProducts.DataKeys[rowIndex].Value);
                LoadProduct(productId);
            }
        }

        private void LoadProduct(int productId)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT ProductId, SKU, Name, Brand, DefaultTaxRateId, IsActive
FROM dbo.Product WHERE ProductId=@id
", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@id", productId);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        hfProductId.Value = Convert.ToString(rd["ProductId"]);
                        txtSKU.Text = Convert.ToString(rd["SKU"]);
                        txtName.Text = Convert.ToString(rd["Name"]);
                        txtBrand.Text = Convert.ToString(rd["Brand"]);
                        string taxId = rd["DefaultTaxRateId"] == DBNull.Value ? "" : Convert.ToString(rd["DefaultTaxRateId"]);
                        if (ddlDefaultTaxRateId.Items.FindByValue(taxId) != null)
                            ddlDefaultTaxRateId.SelectedValue = taxId;
                        else
                            ddlDefaultTaxRateId.SelectedIndex = 0;
                        chkIsActive.Checked = Convert.ToBoolean(rd["IsActive"]);
                    }
                }
            }
            ScriptManager.RegisterStartupScript(this, GetType(), "upd", "initM();", true);
        }

        protected void btnNew_Click(object sender, EventArgs e)
        {
            hfProductId.Value = "";
            txtSKU.Text = "";
            txtName.Text = "";
            txtBrand.Text = "";
            ddlDefaultTaxRateId.SelectedIndex = 0;
            chkIsActive.Checked = true;
            ScriptManager.RegisterStartupScript(this, GetType(), "upd", "initM();", true);
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            string sku = txtSKU.Text.Trim();
            string name = txtName.Text.Trim();
            string brand = txtBrand.Text.Trim();
            object defaultTaxId = string.IsNullOrEmpty(ddlDefaultTaxRateId.SelectedValue) ? (object)DBNull.Value : Convert.ToInt32(ddlDefaultTaxRateId.SelectedValue);
            bool isActive = chkIsActive.Checked;

            try
            {
                using (SqlConnection con = Db.GetConnection())
                {
                    Db.EnsureOpen(con);

                    if (string.IsNullOrEmpty(hfProductId.Value))
                    {
                        using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.Product (SKU, Name, Description, Brand, DefaultTaxRateId, IsActive, CreatedAtUtc)
VALUES (@SKU, @Name, NULL, @Brand, @DefaultTaxRateId, @IsActive, SYSUTCDATETIME());
SELECT SCOPE_IDENTITY();
", con))
                        {
                            cmd.Parameters.AddWithValue("@SKU", sku);
                            cmd.Parameters.AddWithValue("@Name", name);
                            cmd.Parameters.AddWithValue("@Brand", (object)brand ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@DefaultTaxRateId", defaultTaxId);

                            object newId = cmd.ExecuteScalar();
                            hfProductId.Value = Convert.ToString(newId);
                        }
                        Toast("Product created.");
                    }
                    else
                    {
                        using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.Product
SET SKU=@SKU, Name=@Name, Brand=@Brand, DefaultTaxRateId=@DefaultTaxRateId, IsActive=@IsActive
WHERE ProductId=@Id
", con))
                        {
                            cmd.Parameters.AddWithValue("@SKU", sku);
                            cmd.Parameters.AddWithValue("@Name", name);
                            cmd.Parameters.AddWithValue("@Brand", (object)brand ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@DefaultTaxRateId", defaultTaxId);
                            cmd.Parameters.AddWithValue("@IsActive", isActive);
                            cmd.Parameters.AddWithValue("@Id", Convert.ToInt32(hfProductId.Value));
                            cmd.ExecuteNonQuery();
                        }
                        Toast("Product updated.");
                    }
                }

                BindGrid();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    Toast("Duplicate SKU. Please use a unique SKU.");
                }
                else
                {
                    Toast("Save failed: " + ex.Message);
                }
            }
        }

        protected void btnDelete_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(hfProductId.Value)) { Toast("Nothing selected."); return; }

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Product WHERE ProductId=@Id", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@Id", Convert.ToInt32(hfProductId.Value));
                    cmd.ExecuteNonQuery();
                }
                Toast("Deleted.");
                btnNew_Click(sender, e);
                BindGrid();
            }
            catch (SqlException ex)
            {
                // FK delete failure friendly message
                Toast("Delete failed. This product is in use (variants/stock/lines).");
            }
        }

        private void Toast(string msg)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), Guid.NewGuid().ToString(),
                "Toast(" + ToJsString(msg) + ");", true);
        }

        private string ToJsString(string s)
        {
            if (s == null) s = "";
            return "'" + s.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\r", "").Replace("\n", "\\n") + "'";
        }
    }
}
