using BoutiquePOS.Data;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.Script.Services;
using System.Web.Services; // PageMethods
using System.Web.UI;
using System.Web.UI.WebControls;

namespace BoutiquePOS.Web
{
    public partial class PurchaseOrderCreate : Page
    {
        protected override void OnInit(EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindShops();
                BindSuppliers();
                BindTaxRates(); // initial (might be empty until shop selected)
                InitLinesTable();
                LoadPOs();
            }

            // Re-init Materialize + autocomplete after async postbacks
            var s = @"(function(){
                if (M && M.updateTextFields) M.updateTextFields();
                var prm = (Sys && Sys.WebForms) ? Sys.WebForms.PageRequestManager.getInstance() : null;
                if (prm && !window.__poCreateBound) {
                    prm.add_endRequest(function(){ if (M && M.updateTextFields) M.updateTextFields(); setTimeout(function(){ if (typeof(initVariantAuto)==='function') initVariantAuto(); },0); });
                    window.__poCreateBound = true;
                }
                setTimeout(function(){ if (typeof(initVariantAuto)==='function') initVariantAuto(); },0);
            })();";
            ScriptManager.RegisterStartupScript(this, GetType(), "po_create_init", s, true);
        }

        private void Toast(string msg)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), Guid.NewGuid().ToString("N"),
                "Toast(" + ToJsString(msg) + ");", true);
        }
        private string ToJsString(string s) { return s == null ? "''" : "'" + s.Replace("\\", "\\\\").Replace("'", "\\'") + "'"; }

        private void BindShops()
        {
            using (var con = Db.GetConnection())
            using (var cmd = new SqlCommand("SELECT ShopId, Name FROM dbo.Shop WHERE IsActive=1 ORDER BY Name", con))
            {
                Db.EnsureOpen(con);
                using (var rdr = cmd.ExecuteReader())
                {
                    DdShop.Items.Clear();
                    DdShop.Items.Add(new ListItem("-- Select --", ""));
                    while (rdr.Read())
                        DdShop.Items.Add(new ListItem(Convert.ToString(rdr["Name"]), Convert.ToString(rdr["ShopId"])));
                }
            }
        }

        private void BindSuppliers()
        {
            using (var con = Db.GetConnection())
            using (var cmd = new SqlCommand("SELECT SupplierId, Name FROM dbo.Supplier WHERE IsActive=1 ORDER BY Name", con))
            {
                Db.EnsureOpen(con);
                using (var rdr = cmd.ExecuteReader())
                {
                    DdSupplier.Items.Clear();
                    DdSupplier.Items.Add(new ListItem("-- Select --", ""));
                    while (rdr.Read())
                        DdSupplier.Items.Add(new ListItem(Convert.ToString(rdr["Name"]), Convert.ToString(rdr["SupplierId"])));
                }
            }
        }

        private void BindTaxRates()
        {
            DdTax.Items.Clear();
            DdTax.Items.Add(new ListItem("-- None --", ""));
            if (string.IsNullOrEmpty(DdShop.SelectedValue)) return;

            using (var con = Db.GetConnection())
            using (var cmd = new SqlCommand("SELECT TaxRateId, Name FROM dbo.TaxRate WHERE ShopId=@ShopId AND IsActive=1 ORDER BY Name", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(DdShop.SelectedValue);
                using (var rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                        DdTax.Items.Add(new ListItem(Convert.ToString(rdr["Name"]), Convert.ToString(rdr["TaxRateId"])));
                }
            }
        }

        protected void DdShop_SelectedIndexChanged(object sender, EventArgs e)
        {
            // shop changed => refresh tax list
            BindTaxRates();
        }

        private void InitLinesTable()
        {
            var dt = new DataTable();
            dt.Columns.Add("RowNo", typeof(int));
            dt.Columns.Add("VariantId", typeof(int));
            dt.Columns.Add("QtyOrdered", typeof(decimal));
            dt.Columns.Add("CostPrice", typeof(decimal));
            dt.Columns.Add("TaxRateId", typeof(int));
            ViewState["POLines"] = dt;
            BindGrid();
        }

        private DataTable Lines
        {
            get { return (DataTable)ViewState["POLines"]; }
        }

        private void BindGrid()
        {
            Grid.DataSource = Lines;
            Grid.DataBind();
        }
        private void LoadPOs()
        {
            using (var conn = new SqlConnection(ConfigurationManager.ConnectionStrings["PosDb"].ConnectionString))
            using (var cmd = new SqlCommand(@"
            SELECT TOP (1000)
                   POId,
                   ShopId,
                   SupplierId,
                   PONumber,
                   Status,
                   OrderedAtUtc,
                   ReceivedAtUtc,
                   CreatedBy
            FROM dbo.PurchaseOrder
            ORDER BY POId DESC;", conn))
            using (var da = new SqlDataAdapter(cmd))
            {
                var dt = new DataTable();
                da.Fill(dt);
                gvPO.DataSource = dt;      // GridView ID for master grid
                gvPO.DataBind();
            }
        }
        protected void Grid_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Remove")
            {
                int index = Convert.ToInt32(e.CommandArgument);
                var dt = Lines;
                if (index >= 0 && index < dt.Rows.Count)
                {
                    dt.Rows.RemoveAt(index);
                    for (int i = 0; i < dt.Rows.Count; i++) dt.Rows[i]["RowNo"] = i + 1;
                    BindGrid();
                }
            }
        }

        // Binds the detail rows for each PO row
        protected void gvPO_RowDataBound(object sender, System.Web.UI.WebControls.GridViewRowEventArgs e)
        {
            if (e.Row.RowType != System.Web.UI.WebControls.DataControlRowType.DataRow) return;

            // get POId from the current master row
            var poIdObj = DataBinder.Eval(e.Row.DataItem, "POId");
            if (poIdObj == null) return;

            int poId;
            if (!int.TryParse(poIdObj.ToString(), out poId)) return;

            var gvDetails = (System.Web.UI.WebControls.GridView)e.Row.FindControl("gvDetails");
            if (gvDetails == null) return;

            using (var conn = new SqlConnection(ConfigurationManager.ConnectionStrings["PosDb"].ConnectionString))
            using (var cmd = new SqlCommand(@"
            SELECT TOP (1000)
                   POLineId,
                   POId,
                   VariantId,
                   QtyOrdered,
                   QtyReceived,
                   CostPrice,
                   TaxRateId
            FROM dbo.PurchaseOrderLine
            WHERE POId = @POId
            ORDER BY POLineId;", conn))
            {
                cmd.Parameters.Add("@POId", SqlDbType.Int).Value = poId;

                using (var da = new SqlDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    gvDetails.DataSource = dt;   // inner GridView inside template field
                    gvDetails.DataBind();
                }
            }
        }

        protected void BtnAddLine_Click(object sender, EventArgs e)
        {
            int variantId; decimal qty, cost; int taxId = 0;

            if (!int.TryParse(HfVariantId.Value, out variantId))
            {
                Toast("Pick a Variant from the autocomplete list.");
                return;
            }
            if (!decimal.TryParse(TxtQty.Text, out qty) || qty <= 0)
            {
                Toast("Enter a valid quantity (> 0).");
                return;
            }
            if (!decimal.TryParse(TxtCost.Text, out cost))
            {
                Toast("Enter a valid cost.");
                return;
            }
            if (!string.IsNullOrEmpty(DdTax.SelectedValue))
                int.TryParse(DdTax.SelectedValue, out taxId);

            var dt = Lines;
            var row = dt.NewRow();
            row["RowNo"] = dt.Rows.Count + 1;
            row["VariantId"] = variantId;
            row["QtyOrdered"] = qty;
            row["CostPrice"] = cost;
            if (taxId > 0) row["TaxRateId"] = taxId;
            dt.Rows.Add(row);

            BindGrid();

            // clear line inputs
            HfVariantId.Value = "";
            TxtVariantSearch.Text = "";
            TxtQty.Text = "";
            TxtCost.Text = "";
            DdTax.ClearSelection();
        }

        protected void BtnClearLine_Click(object sender, EventArgs e)
        {
            HfVariantId.Value = "";
            TxtVariantSearch.Text = "";
            TxtQty.Text = "";
            TxtCost.Text = "";
            DdTax.ClearSelection();
        }

       
        protected void BtnSave_Click(object sender, EventArgs e)
        {
 
            if (string.IsNullOrEmpty(DdShop.SelectedValue) || string.IsNullOrEmpty(DdSupplier.SelectedValue))
            {
                Toast("Select shop and supplier.");
                return;
            }
            if (Lines.Rows.Count == 0)
            {
                Toast("Add at least one line.");
                return;
            }

            int shopId = Convert.ToInt32(DdShop.SelectedValue);
            int supplierId = Convert.ToInt32(DdSupplier.SelectedValue);
            int userId = Session["UserId"] == null ? 1 : Convert.ToInt32(Session["UserId"]);
            string poNumber = (TxtPONumber.Text ?? "").Trim();
  
            try
            {
                using (var con = Db.GetConnection())
                {
                    Db.EnsureOpen(con);
                    using (var tx = con.BeginTransaction())
                    {
                        // Generate PO number if blank
                        if (poNumber.Length == 0)
                        {
                            using (var gen = new SqlCommand("dbo.spNextDocNo", con, tx))
                            {
                                gen.CommandType = CommandType.StoredProcedure;
                                gen.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId;
                                var pOut = gen.Parameters.Add("@DocNo", SqlDbType.NVarChar, 40);
                                pOut.Direction = ParameterDirection.Output;
                                gen.ExecuteNonQuery();
                                poNumber = Convert.ToString(pOut.Value);
                            }
                        }
                    
                        int poId;

                        using (var cmd = new SqlCommand(@"
INSERT INTO dbo.PurchaseOrder (ShopId, SupplierId, PONumber, Status, OrderedAtUtc, CreatedBy)
VALUES (@ShopId, @SupplierId, @PONumber, 'DRAFT', SYSUTCDATETIME(), @CreatedBy);
SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
                        {
                            cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId;
                            cmd.Parameters.Add("@SupplierId", SqlDbType.Int).Value = supplierId;
                            cmd.Parameters.Add("@PONumber", SqlDbType.NVarChar, 40).Value = poNumber;
                            cmd.Parameters.Add("@CreatedBy", SqlDbType.Int).Value = userId;
                            poId = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                
                        foreach (DataRow r in Lines.Rows)
                        {
                            using (var cmd = new SqlCommand(@"
INSERT INTO dbo.PurchaseOrderLine (POId, VariantId, QtyOrdered, QtyReceived, CostPrice, TaxRateId)
VALUES (@POId, @VariantId, @QtyOrdered, 0, @CostPrice, @TaxRateId);", con, tx))
                            {
                                cmd.Parameters.Add("@POId", SqlDbType.Int).Value = poId;
                                cmd.Parameters.Add("@VariantId", SqlDbType.Int).Value = Convert.ToInt32(r["VariantId"]);
                                cmd.Parameters.Add("@QtyOrdered", SqlDbType.Decimal).Value = Convert.ToDecimal(r["QtyOrdered"]);
                                cmd.Parameters.Add("@CostPrice", SqlDbType.Decimal).Value = Convert.ToDecimal(r["CostPrice"]);
                                if (r.IsNull("TaxRateId"))
                                    cmd.Parameters.Add("@TaxRateId", SqlDbType.Int).Value = DBNull.Value;
                                else
                                    cmd.Parameters.Add("@TaxRateId", SqlDbType.Int).Value = Convert.ToInt32(r["TaxRateId"]);
                                cmd.ExecuteNonQuery();
                            }
                        }
                 
                        using (var cmd = new SqlCommand("UPDATE dbo.PurchaseOrder SET Status='CREATED' WHERE POId=@POId", con, tx))
                        {
                            cmd.Parameters.Add("@POId", SqlDbType.Int).Value = poId;
                            cmd.ExecuteNonQuery();
                        }

                        tx.Commit();
                        Toast("PO saved: " + poNumber);
                        // reset
                        TxtPONumber.Text = "";
                        InitLinesTable();
                        LoadPOs(); 

                    }
                }
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                    Toast("Duplicate PO Number for this shop. Change PONumber and try again.");
                else
                    Toast("Error: " + ex.Message);
            }

        }

        // ---------- Autocomplete: Variant Suggest ----------
        public class VariantSuggestion
        {
            public int VariantId;
            public string Label;
            public string Barcode;
        }

        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public static VariantSuggestion[] VariantSuggest(string q, string shopId)
        {
            var list = new System.Collections.Generic.List<VariantSuggestion>();
            q = (q ?? "").Trim();
            int sId = 0; if (!string.IsNullOrEmpty(shopId)) int.TryParse(shopId, out sId);

            using (var con = Db.GetConnection())
            using (var cmd = new SqlCommand(@"
SELECT TOP 20 pv.VariantId,
       (p.SKU + N' - ' + p.Name + N' / ' + pv.VariantSku) AS Label,
       pv.Barcode
FROM dbo.ProductVariant pv
JOIN dbo.Product p ON p.ProductId = pv.ProductId
WHERE (@q = '' 
       OR pv.VariantSku LIKE '%'+@q+'%' 
       OR ISNULL(pv.Barcode,'') LIKE '%'+@q+'%' 
       OR p.SKU LIKE '%'+@q+'%' 
       OR p.Name LIKE '%'+@q+'%')
ORDER BY p.Name, pv.VariantSku;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@q", SqlDbType.NVarChar, 200).Value = q;
                using (var rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        var s = new VariantSuggestion();
                        s.VariantId = Convert.ToInt32(rdr["VariantId"]);
                        s.Label = Convert.ToString(rdr["Label"]);
                        s.Barcode = rdr["Barcode"] == DBNull.Value ? null : Convert.ToString(rdr["Barcode"]);
                        list.Add(s);
                    }
                }
            }

            return list.ToArray();
        }

       
    }
}
