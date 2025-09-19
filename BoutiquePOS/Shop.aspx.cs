using BoutiquePOS.Data;  // Same helper as PosRegister (Db.GetConnection)
using System;
using System.Data;
using System.Data.SqlClient;
using System.Net.NetworkInformation;
using System.Web.UI;
using System.Xml.Linq;

namespace BoutiquePOS
{
    public partial class Shop : System.Web.UI.Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            // If you still haven't wired jQuery ScriptResourceMapping globally,
            // this line will prevent the unobtrusive validation jQuery error.
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) BindGrid();
        }

        protected void btnSearch_Click(object sender, EventArgs e) { BindGrid(); }

        protected void gvShops_SelectedIndexChanged(object sender, EventArgs e)
        {
            int id = Convert.ToInt32(gvShops.SelectedDataKey.Value);
            LoadShop(id);
            Toast("Loaded shop for editing.");
        }

        protected void btnNew_Click(object sender, EventArgs e)
        {
            ClearForm();
            Toast("Ready to create a new shop.");
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            try
            {
                if (string.IsNullOrWhiteSpace(hfShopId.Value)) InsertShop();
                else UpdateShop();

                BindGrid();
                lblMsg.Text = "Saved.";
                Toast("Shop saved.");
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                    lblMsg.Text = "Error: Duplicate shop code.";
                else
                    lblMsg.Text = "Error: " + ex.Message;
                Toast(lblMsg.Text);
            }
            catch (Exception ex)
            {
                lblMsg.Text = "Error: " + ex.Message;
                Toast(lblMsg.Text);
            }
        }

        protected void btnDelete_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(hfShopId.Value))
            {
                lblMsg.Text = "Select a shop first.";
                Toast(lblMsg.Text);
                return;
            }

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Shop WHERE ShopId=@ShopId", con))
                {
                    cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(hfShopId.Value);
                    cmd.ExecuteNonQuery();
                }
                ClearForm();
                BindGrid();
                lblMsg.Text = "Deleted.";
                Toast("Shop deleted.");
            }
            catch
            {
                lblMsg.Text = "Cannot delete this shop because it has related records.";
                Toast(lblMsg.Text);
            }
        }

        private void BindGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT TOP 500 ShopId, Code, Name, City, Email, CurrencyCode, TaxInclusive, IsActive
                FROM dbo.Shop
                WHERE (@q IS NULL OR Code LIKE @like OR Name LIKE @like)
                ORDER BY CreatedAtUtc DESC", con))
            {
                string q = string.IsNullOrWhiteSpace(txtSearch.Text) ? null : txtSearch.Text.Trim();
                cmd.Parameters.Add("@q", SqlDbType.NVarChar, 120).Value = (object)q ?? DBNull.Value;
                cmd.Parameters.Add("@like", SqlDbType.NVarChar, 200).Value = q != null ? ("%" + q + "%") : (object)DBNull.Value;

                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    gvShops.DataSource = dt;
                    gvShops.DataBind();
                }
            }
        }

        private void LoadShop(int shopId)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT ShopId, Code, Name, AddressLine1, AddressLine2, City, StateProvince, PostalCode, Country,
                       CurrencyCode, TaxInclusive, Phone, Email, IsActive
                FROM dbo.Shop WHERE ShopId = @ShopId", con))
            {
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId;

                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        hfShopId.Value = rd["ShopId"].ToString();
                        txtCode.Text = Convert.ToString(rd["Code"]);
                        txtName.Text = Convert.ToString(rd["Name"]);
                        txtAddress1.Text = Convert.ToString(rd["AddressLine1"]);
                        txtAddress2.Text = Convert.ToString(rd["AddressLine2"]);
                        txtCity.Text = Convert.ToString(rd["City"]);
                        txtState.Text = Convert.ToString(rd["StateProvince"]);
                        txtPostal.Text = Convert.ToString(rd["PostalCode"]);
                        txtCountry.Text = Convert.ToString(rd["Country"]);
                        txtCurrency.Text = Convert.ToString(rd["CurrencyCode"]);
                        chkTaxInclusive.Checked = rd["TaxInclusive"] != DBNull.Value && (bool)rd["TaxInclusive"];
                        txtPhone.Text = Convert.ToString(rd["Phone"]);
                        txtEmail.Text = Convert.ToString(rd["Email"]);
                        chkIsActive.Checked = rd["IsActive"] != DBNull.Value && (bool)rd["IsActive"];
                        lblMsg.Text = "";
                    }
                }
            }
        }

        private void InsertShop()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                INSERT INTO dbo.Shop
                  (Code, Name, AddressLine1, AddressLine2, City, StateProvince, PostalCode, Country,
                   CurrencyCode, TaxInclusive, Phone, Email, IsActive, CreatedAtUtc)
                VALUES
                  (@Code, @Name, @Address1, @Address2, @City, @State, @Postal, @Country,
                   @Currency, @TaxIncl, @Phone, @Email, @IsActive, SYSUTCDATETIME());
                SELECT SCOPE_IDENTITY();", con))
            {
                FillShopParameters(cmd);
                object scalar = cmd.ExecuteScalar();
                int newId = Convert.ToInt32(scalar);
                hfShopId.Value = newId.ToString();
            }
        }

        private void UpdateShop()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                UPDATE dbo.Shop SET
                  Code=@Code, Name=@Name, AddressLine1=@Address1, AddressLine2=@Address2,
                  City=@City, StateProvince=@State, PostalCode=@Postal, Country=@Country,
                  CurrencyCode=@Currency, TaxInclusive=@TaxIncl, Phone=@Phone, Email=@Email,
                  IsActive=@IsActive, UpdatedAtUtc=SYSUTCDATETIME()
                WHERE ShopId=@ShopId", con))
            {
                FillShopParameters(cmd);
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(hfShopId.Value);
                cmd.ExecuteNonQuery();
            }
        }

        private void FillShopParameters(SqlCommand cmd)
        {
            cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 20).Value = txtCode.Text.Trim();
            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 120).Value = txtName.Text.Trim();
            cmd.Parameters.Add("@Address1", SqlDbType.NVarChar, 200).Value = (object)NullIfEmpty(txtAddress1.Text) ?? DBNull.Value;
            cmd.Parameters.Add("@Address2", SqlDbType.NVarChar, 200).Value = (object)NullIfEmpty(txtAddress2.Text) ?? DBNull.Value;
            cmd.Parameters.Add("@City", SqlDbType.NVarChar, 100).Value = (object)NullIfEmpty(txtCity.Text) ?? DBNull.Value;
            cmd.Parameters.Add("@State", SqlDbType.NVarChar, 100).Value = (object)NullIfEmpty(txtState.Text) ?? DBNull.Value;
            cmd.Parameters.Add("@Postal", SqlDbType.NVarChar, 20).Value = (object)NullIfEmpty(txtPostal.Text) ?? DBNull.Value;
            cmd.Parameters.Add("@Country", SqlDbType.NVarChar, 100).Value = (object)NullIfEmpty(txtCountry.Text) ?? DBNull.Value;
            cmd.Parameters.Add("@Currency", SqlDbType.Char, 3).Value = txtCurrency.Text.Trim().ToUpperInvariant();
            cmd.Parameters.Add("@TaxIncl", SqlDbType.Bit).Value = chkTaxInclusive.Checked;
            cmd.Parameters.Add("@Phone", SqlDbType.NVarChar, 50).Value = (object)NullIfEmpty(txtPhone.Text) ?? DBNull.Value;
            cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 120).Value = (object)NullIfEmpty(txtEmail.Text) ?? DBNull.Value;
            cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = chkIsActive.Checked;
        }

        private string NullIfEmpty(string s) { return string.IsNullOrWhiteSpace(s) ? null : s.Trim(); }

        private void ClearForm()
        {
            hfShopId.Value = "";
            txtCode.Text = "";
            txtName.Text = "";
            txtAddress1.Text = "";
            txtAddress2.Text = "";
            txtCity.Text = "";
            txtState.Text = "";
            txtPostal.Text = "";
            txtCountry.Text = "";
            txtCurrency.Text = "USD"; // change default (e.g., PKR) if you prefer
            chkTaxInclusive.Checked = false;
            txtPhone.Text = "";
            txtEmail.Text = "";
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
