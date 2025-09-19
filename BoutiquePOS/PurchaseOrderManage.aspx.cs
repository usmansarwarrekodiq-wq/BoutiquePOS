using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using BoutiquePOS.Data;

namespace BoutiquePOS.Web
{
    public partial class PurchaseOrderManage : Page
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
            }

            // Re-init Materialize after async postbacks
            var s = @"(function(){
                if (M && M.updateTextFields) M.updateTextFields();
                var prm = (Sys && Sys.WebForms) ? Sys.WebForms.PageRequestManager.getInstance() : null;
                if (prm && !window.__poManageBound) {
                    prm.add_endRequest(function(){ if (M && M.updateTextFields) M.updateTextFields(); });
                    window.__poManageBound = true;
                }
            })();";
            ScriptManager.RegisterStartupScript(this, GetType(), "po_manage_init", s, true);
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

        private void BindPOs()
        {
            DdPO.Items.Clear();
            DdPO.Items.Add(new ListItem("-- Select --", ""));
            if (string.IsNullOrEmpty(DdShop.SelectedValue)) return;

            using (var con = Db.GetConnection())
            using (var cmd = new SqlCommand(@"
SELECT POId, PONumber + ' - ' + Status AS Caption
FROM dbo.PurchaseOrder
WHERE ShopId=@ShopId AND Status IN ('DRAFT','CREATED')
ORDER BY POId DESC;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(DdShop.SelectedValue);
                using (var rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                        DdPO.Items.Add(new ListItem(Convert.ToString(rdr["Caption"]), Convert.ToString(rdr["POId"])));
                }
            }
        }

        protected void DdShop_SelectedIndexChanged(object sender, EventArgs e)
        {
            TxtStatus.Text = "";
            TxtSupplier.Text = "";
            TxtPONumber.Text = "";
            Grid.DataSource = null; Grid.DataBind();
            BindPOs();
        }

        protected void DdPO_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadPO();
        }

        private void LoadPO()
        {
            if (string.IsNullOrEmpty(DdPO.SelectedValue))
            {
                TxtStatus.Text = "";
                TxtSupplier.Text = "";
                TxtPONumber.Text = "";
                Grid.DataSource = null; Grid.DataBind();
                return;
            }

            using (var con = Db.GetConnection())
            {
                Db.EnsureOpen(con);

                using (var cmd = new SqlCommand(@"
SELECT po.POId, po.Status, po.PONumber, s.Name AS SupplierName
FROM dbo.PurchaseOrder po
JOIN dbo.Supplier s ON s.SupplierId = po.SupplierId
WHERE po.POId=@POId;", con))
                {
                    cmd.Parameters.Add("@POId", SqlDbType.Int).Value = Convert.ToInt32(DdPO.SelectedValue);
                    using (var rdr = cmd.ExecuteReader())
                    {
                        if (rdr.Read())
                        {
                            TxtStatus.Text = Convert.ToString(rdr["Status"]);
                            TxtPONumber.Text = Convert.ToString(rdr["PONumber"]);
                            TxtSupplier.Text = Convert.ToString(rdr["SupplierName"]);
                        }
                    }
                }

                using (var cmd = new SqlCommand(@"
SELECT POLineId, VariantId, QtyOrdered, QtyReceived, CostPrice, TaxRateId
FROM dbo.PurchaseOrderLine
WHERE POId=@POId
ORDER BY POLineId;", con))
                {
                    cmd.Parameters.Add("@POId", SqlDbType.Int).Value = Convert.ToInt32(DdPO.SelectedValue);
                    using (var da = new SqlDataAdapter(cmd))
                    {
                        var dt = new DataTable();
                        da.Fill(dt);
                        Grid.DataSource = dt;
                        Grid.DataBind();
                    }
                }
            }
        }

        protected void Grid_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "DeleteLine")
            {
                int index = Convert.ToInt32(e.CommandArgument);
                var lineId = Convert.ToInt32(((DataTable)Grid.DataSource ?? GetGridData()).Rows[index]["POLineId"]);

                // Only allow delete if QtyReceived == 0 and status is deletable
                string status = (TxtStatus.Text ?? "").Trim().ToUpperInvariant();
                if (status != "DRAFT" && status != "CREATED")
                {
                    Toast("Cannot delete lines when PO status is not DRAFT/CREATED.");
                    return;
                }

                DataRow row = GetGridData().Rows[index];
                decimal already = Convert.ToDecimal(row["QtyReceived"]);
                if (already != 0m)
                {
                    Toast("Cannot delete: line has received quantity.");
                    return;
                }

                try
                {
                    using (var con = Db.GetConnection())
                    {
                        Db.EnsureOpen(con);
                        using (var cmd = new SqlCommand("DELETE FROM dbo.PurchaseOrderLine WHERE POLineId=@id", con))
                        {
                            cmd.Parameters.Add("@id", SqlDbType.Int).Value = lineId;
                            int n = cmd.ExecuteNonQuery();
                            if (n == 0) Toast("Line not found.");
                            else Toast("Line deleted.");
                        }
                    }
                    LoadPO();
                }
                catch (SqlException ex)
                {
                    if (ex.Number == 547) Toast("Cannot delete line due to references.");
                    else Toast("Error: " + ex.Message);
                }
            }
        }

        private DataTable GetGridData()
        {
            // Re-query lines to map DataSource when Grid.DataSource is null after postback
            var dt = new DataTable();
            if (string.IsNullOrEmpty(DdPO.SelectedValue)) return dt;

            using (var con = Db.GetConnection())
            using (var cmd = new SqlCommand(@"
SELECT POLineId, VariantId, QtyOrdered, QtyReceived, CostPrice, TaxRateId
FROM dbo.PurchaseOrderLine
WHERE POId=@POId
ORDER BY POLineId;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@POId", SqlDbType.Int).Value = Convert.ToInt32(DdPO.SelectedValue);
                using (var da = new SqlDataAdapter(cmd))
                    da.Fill(dt);
            }
            return dt;
        }

        protected void BtnDeletePO_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(DdPO.SelectedValue))
            {
                Toast("Select a PO.");
                return;
            }

            int poId = Convert.ToInt32(DdPO.SelectedValue);

            // check status + any received qty
            using (var con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                string status = null;
                using (var chk = new SqlCommand("SELECT Status FROM dbo.PurchaseOrder WHERE POId=@id", con))
                {
                    chk.Parameters.Add("@id", SqlDbType.Int).Value = poId;
                    var o = chk.ExecuteScalar();
                    status = (o == null || o == DBNull.Value) ? null : Convert.ToString(o);
                }
                if (string.IsNullOrEmpty(status) || (status.ToUpperInvariant() != "DRAFT" && status.ToUpperInvariant() != "CREATED"))
                {
                    Toast("Only DRAFT/CREATED POs can be deleted.");
                    return;
                }
                using (var chk = new SqlCommand("SELECT COUNT(1) FROM dbo.PurchaseOrderLine WHERE POId=@id AND QtyReceived <> 0", con))
                {
                    chk.Parameters.Add("@id", SqlDbType.Int).Value = poId;
                    int hasRecv = Convert.ToInt32(chk.ExecuteScalar());
                    if (hasRecv > 0)
                    {
                        Toast("Cannot delete PO: one or more lines already received.");
                        return;
                    }
                }
            }

            try
            {
                using (var con = Db.GetConnection())
                {
                    Db.EnsureOpen(con);
                    using (var tx = con.BeginTransaction())
                    {
                        using (var cmd = new SqlCommand("DELETE FROM dbo.PurchaseOrderLine WHERE POId=@id", con, tx))
                        {
                            cmd.Parameters.Add("@id", SqlDbType.Int).Value = poId;
                            cmd.ExecuteNonQuery();
                        }
                        using (var cmd = new SqlCommand("DELETE FROM dbo.PurchaseOrder WHERE POId=@id", con, tx))
                        {
                            cmd.Parameters.Add("@id", SqlDbType.Int).Value = poId;
                            int n = cmd.ExecuteNonQuery();
                            if (n == 0) { tx.Rollback(); Toast("PO not found."); return; }
                        }
                        tx.Commit();
                    }
                }
                Toast("PO deleted.");
                // Refresh lists
                BindPOs();
                DdPO.SelectedIndex = 0;
                LoadPO();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547)
                    Toast("Cannot delete PO due to references.");
                else
                    Toast("Error: " + ex.Message);
            }
        }
    }
}
