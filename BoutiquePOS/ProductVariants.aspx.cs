using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using BoutiquePOS.Data; // Adjust if different

namespace BoutiquePOS.Web
{
    public partial class ProductVariants : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindProducts();
                BindGrid();
                chkIsActive.Checked = true;
            }
        }

        private void BindProducts()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT ProductId, Name + ' (' + SKU + ')' AS Display FROM dbo.Product WHERE IsActive=1 ORDER BY Name", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    ddlProductId.Items.Clear();
                    ddlProductId.Items.Add(new System.Web.UI.WebControls.ListItem("-- Select --", ""));
                    while (rd.Read())
                    {
                        ddlProductId.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(rd["Display"]),
                            Convert.ToString(rd["ProductId"])));
                    }
                }
            }
        }

        private void BindGrid()
        {
            string q = txtSearch.Text.Trim();

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT v.VariantId, p.Name AS ProductName, v.VariantSku, v.Barcode, v.BasePrice, v.CostPrice, v.IsActive
FROM dbo.ProductVariant v
JOIN dbo.Product p ON p.ProductId = v.ProductId
WHERE (@q='' OR p.Name LIKE @like OR v.VariantSku LIKE @like OR v.Barcode LIKE @like)
ORDER BY v.VariantId DESC
", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@q", q);
                cmd.Parameters.AddWithValue("@like", "%" + q + "%");

                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    gvVariants.DataSource = dt;
                    gvVariants.DataBind();
                }
            }
        }

        protected void txtSearch_TextChanged(object sender, EventArgs e)
        {
            BindGrid();
        }

        protected void gvVariants_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            gvVariants.PageIndex = e.NewPageIndex;
            BindGrid();
        }

        protected void gvVariants_RowCommand(object sender, System.Web.UI.WebControls.GridViewCommandEventArgs e)
        {
            if (e.CommandName == "selectRow")
            {
                int rowIndex = Convert.ToInt32(e.CommandArgument);
                int variantId = Convert.ToInt32(gvVariants.DataKeys[rowIndex].Value);
                LoadVariant(variantId);
            }
        }

        private void LoadVariant(int variantId)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT VariantId, ProductId, VariantSku, Barcode, BasePrice, CostPrice, IsActive
FROM dbo.ProductVariant WHERE VariantId=@id
", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@id", variantId);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        hfVariantId.Value = Convert.ToString(rd["VariantId"]);
                        string pid = Convert.ToString(rd["ProductId"]);
                        if (ddlProductId.Items.FindByValue(pid) != null) ddlProductId.SelectedValue = pid;
                        txtVariantSku.Text = Convert.ToString(rd["VariantSku"]);
                        txtBarcode.Text = Convert.ToString(rd["Barcode"]);
                        txtBasePrice.Text = Convert.ToDecimal(rd["BasePrice"]).ToString("0.####");
                        txtCostPrice.Text = Convert.ToDecimal(rd["CostPrice"]).ToString("0.####");
                        chkIsActive.Checked = Convert.ToBoolean(rd["IsActive"]);
                    }
                }
            }
            ScriptManager.RegisterStartupScript(this, GetType(), "upd", "initM();", true);
        }

        protected void btnNew_Click(object sender, EventArgs e)
        {
            hfVariantId.Value = "";
            ddlProductId.SelectedIndex = 0;
            txtVariantSku.Text = "";
            txtBarcode.Text = "";
            txtBasePrice.Text = "";
            txtCostPrice.Text = "";
            chkIsActive.Checked = true;
            ScriptManager.RegisterStartupScript(this, GetType(), "upd", "initM();", true);
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            int productId = Convert.ToInt32(ddlProductId.SelectedValue);
            string vsku = txtVariantSku.Text.Trim();
            object barcode = string.IsNullOrWhiteSpace(txtBarcode.Text) ? (object)DBNull.Value : txtBarcode.Text.Trim();
            decimal basePrice, costPrice;
            decimal.TryParse(txtBasePrice.Text.Trim(), out basePrice);
            decimal.TryParse(txtCostPrice.Text.Trim(), out costPrice);
            bool isActive = chkIsActive.Checked;

            try
            {
                using (SqlConnection con = Db.GetConnection())
                {
                    Db.EnsureOpen(con);

                    if (string.IsNullOrEmpty(hfVariantId.Value))
                    {
                        using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.ProductVariant (ProductId, VariantSku, Barcode, AttributesJson, BasePrice, CostPrice, IsActive)
VALUES (@ProductId, @VariantSku, @Barcode, NULL, @BasePrice, @CostPrice, @IsActive);
SELECT SCOPE_IDENTITY();
", con))
                        {
                            cmd.Parameters.AddWithValue("@ProductId", productId);
                            cmd.Parameters.AddWithValue("@VariantSku", vsku);
                            cmd.Parameters.AddWithValue("@Barcode", barcode);
                            cmd.Parameters.AddWithValue("@BasePrice", basePrice);
                            cmd.Parameters.AddWithValue("@CostPrice", costPrice);
                            cmd.Parameters.AddWithValue("@IsActive", isActive);

                            object newId = cmd.ExecuteScalar();
                            hfVariantId.Value = Convert.ToString(newId);
                        }
                        Toast("Variant created.");
                    }
                    else
                    {
                        using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.ProductVariant
SET ProductId=@ProductId, VariantSku=@VariantSku, Barcode=@Barcode, BasePrice=@BasePrice, CostPrice=@CostPrice, IsActive=@IsActive
WHERE VariantId=@Id
", con))
                        {
                            cmd.Parameters.AddWithValue("@ProductId", productId);
                            cmd.Parameters.AddWithValue("@VariantSku", vsku);
                            cmd.Parameters.AddWithValue("@Barcode", barcode);
                            cmd.Parameters.AddWithValue("@BasePrice", basePrice);
                            cmd.Parameters.AddWithValue("@CostPrice", costPrice);
                            cmd.Parameters.AddWithValue("@IsActive", isActive);
                            cmd.Parameters.AddWithValue("@Id", Convert.ToInt32(hfVariantId.Value));
                            cmd.ExecuteNonQuery();
                        }
                        Toast("Variant updated.");
                    }
                }

                BindGrid();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    // Could be Barcode unique or (ProductId, VariantSku) unique
                    Toast("Duplicate value (Barcode or Variant SKU within the selected Product).");
                }
                else
                {
                    Toast("Save failed: " + ex.Message);
                }
            }
        }

        protected void btnDelete_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(hfVariantId.Value)) { Toast("Nothing selected."); return; }

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.ProductVariant WHERE VariantId=@Id", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@Id", Convert.ToInt32(hfVariantId.Value));
                    cmd.ExecuteNonQuery();
                }
                Toast("Deleted.");
                btnNew_Click(sender, e);
                BindGrid();
            }
            catch (SqlException)
            {
                Toast("Delete failed. Variant is referenced (stock, sales, PO lines, bundles).");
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
