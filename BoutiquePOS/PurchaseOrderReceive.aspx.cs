using BoutiquePOS.Data;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace BoutiquePOS.Web
{
    public partial class PurchaseOrderReceive : Page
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
                BindShops(); LoadPOs();
            }

            var s = @"(function(){
                if (M && M.updateTextFields) M.updateTextFields();
                if (Sys && Sys.WebForms) {
                    var prm = Sys.WebForms.PageRequestManager.getInstance();
                    if (!window.__poReceiveBound) {
                        prm.add_endRequest(function(){ if (M && M.updateTextFields) M.updateTextFields(); });
                        window.__poReceiveBound = true;
                    }
                }
            })();";
            ScriptManager.RegisterStartupScript(this, GetType(), "po_receive_init", s, true);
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
            if (string.IsNullOrEmpty(DdShop.SelectedValue)) return;
            using (var con = Db.GetConnection())
            using (var cmd = new SqlCommand(@"
SELECT POId, PONumber + ' - ' + Status AS Caption
FROM dbo.PurchaseOrder
WHERE ShopId=@ShopId AND Status IN ('CREATED','PARTIAL') 
ORDER BY POId DESC", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(DdShop.SelectedValue);
                using (var rdr = cmd.ExecuteReader())
                {
                    DdPO.Items.Clear();
                    DdPO.Items.Add(new ListItem("-- Select --", ""));
                    while (rdr.Read())
                        DdPO.Items.Add(new ListItem(Convert.ToString(rdr["Caption"]), Convert.ToString(rdr["POId"])));
                }
            }
        }

        protected void DdShop_SelectedIndexChanged(object sender, EventArgs e)
        {
            DdPO.Items.Clear();
            Grid.DataSource = null; Grid.DataBind();
            if (!string.IsNullOrEmpty(DdShop.SelectedValue)) BindPOs();
        }

        protected void DdPO_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindLines();
        }

        private void BindLines()
        {
            if (string.IsNullOrEmpty(DdPO.SelectedValue)) { Grid.DataSource = null; Grid.DataBind(); return; }

            using (var con = Db.GetConnection())
            using (var cmd = new SqlCommand(@"
SELECT pol.POLineId, pol.VariantId, pol.QtyOrdered, pol.QtyReceived, pol.CostPrice,
       (pol.QtyOrdered - pol.QtyReceived) AS Remaining,
       pol.QtyOrdered AS ReceiveNowDefault
FROM dbo.PurchaseOrderLine pol
WHERE pol.POId=@POId
ORDER BY pol.POLineId", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.Add("@POId", SqlDbType.Int).Value = Convert.ToInt32(DdPO.SelectedValue);
                using (var da = new SqlDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    // Create bindable view with a ReceiveNow column (default to remaining + already received = ordered)
                    dt.Columns.Add("ReceiveNow", typeof(decimal));
                    foreach (DataRow r in dt.Rows)
                    {
                        var rem = Convert.ToDecimal(r["Remaining"]);
                        var already = Convert.ToDecimal(r["QtyReceived"]);
                        var ordered = Convert.ToDecimal(r["QtyOrdered"]);
                        // default input: set to ordered (you said equal to order qty) but user can change
                        r["ReceiveNow"] = ordered;
                    }
                    Grid.DataSource = dt;
                    Grid.DataBind();
                }
            }
        }
        private static string StatusRowCss(string status)
        {
            if (status == null) return string.Empty;
            switch (status.Trim().ToUpperInvariant())
            {
                case "DRAFT": return "row-draft";
                case "CREATED": return "row-created";
                case "PARTIAL": return "row-partial";
                case "RECEIVED": return "row-received";
                case "CANCELLED":
                case "CANCELED": return "row-canceled";
                default: return string.Empty;
            }
        }

        private static string StatusChipCss(string status)
        {
            if (status == null) return "chip";
            switch (status.Trim().ToUpperInvariant())
            {
                case "DRAFT": return "chip grey lighten-1 white-text";
                case "CREATED": return "chip blue lighten-1 white-text";
                case "PARTIAL": return "chip amber darken-2 white-text";
                case "RECEIVED": return "chip green darken-2 white-text";
                case "CANCELLED":
                case "CANCELED": return "chip red darken-2 white-text";
                default: return "chip";
            }
        }

        protected void gvPO_RowDataBound(object sender, System.Web.UI.WebControls.GridViewRowEventArgs e)
        {
            if (e.Row.RowType != System.Web.UI.WebControls.DataControlRowType.DataRow) return;

            // ----- STATUS COLORING (row + chip)
            var statusObj = DataBinder.Eval(e.Row.DataItem, "Status");
            var status = statusObj == null ? "" : statusObj.ToString();

            // set row class
            var rowClass = StatusRowCss(status);
            if (!string.IsNullOrEmpty(rowClass))
            {
                var existing = e.Row.Attributes["class"];
                e.Row.Attributes["class"] = string.IsNullOrEmpty(existing) ? rowClass : (existing + " " + rowClass);
            }

            // set chip class if TemplateField used
            var sp = e.Row.FindControl("SpStatus") as System.Web.UI.HtmlControls.HtmlGenericControl;
            if (sp != null)
            {
                sp.Attributes["class"] = StatusChipCss(status);
                sp.InnerText = status; // ensure text is set exactly
            }

            // ----- your existing nested grid logic -----
            var poIdObj = DataBinder.Eval(e.Row.DataItem, "POId");
            if (poIdObj == null) return;

            int poId; if (!int.TryParse(poIdObj.ToString(), out poId)) return;

            var gvDetails = (System.Web.UI.WebControls.GridView)e.Row.FindControl("gvDetails");
            if (gvDetails == null) return;

            using (var conn = new SqlConnection(ConfigurationManager.ConnectionStrings["PosDb"].ConnectionString))
            using (var cmd = new SqlCommand(@"
        SELECT POLineId, POId, VariantId, QtyOrdered, QtyReceived, CostPrice, TaxRateId
        FROM dbo.PurchaseOrderLine
        WHERE POId = @POId
        ORDER BY POLineId;", conn))
            {
                cmd.Parameters.Add("@POId", SqlDbType.Int).Value = poId;
                using (var da = new SqlDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    gvDetails.DataSource = dt;
                    gvDetails.DataBind();
                }
            }

            // OPTIONAL: color detail lines by receive progress
            foreach (System.Web.UI.WebControls.GridViewRow r in gvDetails.Rows)
            {
                if (r.RowType != System.Web.UI.WebControls.DataControlRowType.DataRow) continue;

                // assuming BoundFields order: POLineId, VariantId, QtyOrdered, QtyReceived, CostPrice, TaxRateId
                decimal ordered = 0, received = 0;
                decimal.TryParse(r.Cells[2].Text, out ordered);
                decimal.TryParse(r.Cells[3].Text, out received);

                string cls = "";
                if (received == 0) cls = "row-draft";    // none received yet
                else if (received < ordered) cls = "row-partial";  // partial
                else if (received == ordered) cls = "row-received"; // fully received
                else cls = "row-created";  // over-received (highlight differently)

                var exist = r.Attributes["class"];
                r.Attributes["class"] = string.IsNullOrEmpty(exist) ? cls : (exist + " " + cls);
            }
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
        protected void BtnReceive_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(DdPO.SelectedValue)) { Toast("Select a PO."); return; }

            int poId = Convert.ToInt32(DdPO.SelectedValue);
            int shopId = Convert.ToInt32(DdShop.SelectedValue);
            int userId = Session["UserId"] == null ? 1 : Convert.ToInt32(Session["UserId"]);

            // Gather user-entered quantities
            var table = new DataTable();
            table.Columns.Add("POLineId", typeof(int));
            table.Columns.Add("ReceiveNow", typeof(decimal));
            foreach (GridViewRow row in Grid.Rows)
            {
                int lineId = Convert.ToInt32(Grid.DataKeys[row.RowIndex].Value);
                var txt = (TextBox)row.FindControl("TxtReceiveNow");
                decimal recv; if (!decimal.TryParse(txt.Text, out recv)) recv = 0;
                table.Rows.Add(lineId, recv);
            }

            //try
            //{
            using (var con = Db.GetConnection())
                {
                    Db.EnsureOpen(con);
                    using (var tx = con.BeginTransaction())
                    {
                        // Load current lines to compute deltas
                        var current = new DataTable();
                        using (var cmd = new SqlCommand(@"
SELECT POLineId, VariantId, QtyOrdered, QtyReceived, CostPrice
FROM dbo.PurchaseOrderLine WHERE POId=@POId", con, tx))
                        {
                            cmd.Parameters.Add("@POId", SqlDbType.Int).Value = poId;
                            using (var da = new SqlDataAdapter(cmd))
                                da.Fill(current);
                        }

                        bool allReceived = true;

                        foreach (DataRow input in table.Rows)
                        {
                            int lineId = (int)input["POLineId"];
                            decimal newReceived = (decimal)input["ReceiveNow"];

                            DataRow cur = null;
                            foreach (DataRow r in current.Rows)
                                if ((int)r["POLineId"] == lineId) { cur = r; break; }
                            if (cur == null) continue;

                            decimal already = Convert.ToDecimal(cur["QtyReceived"]);
                            decimal ordered = Convert.ToDecimal(cur["QtyOrdered"]);
                            int variantId = Convert.ToInt32(cur["VariantId"]);
                            decimal cost = Convert.ToDecimal(cur["CostPrice"]);

                            // delta = new - already; allow over or under vs ordered
                            decimal delta = newReceived - already;
                            if (delta != 0)
                            {
                                // update line received
                                using (var up = new SqlCommand("UPDATE dbo.PurchaseOrderLine SET QtyReceived=@r WHERE POLineId=@id", con, tx))
                                {
                                    up.Parameters.Add("@r", SqlDbType.Decimal).Value = newReceived;
                                    up.Parameters.Add("@id", SqlDbType.Int).Value = lineId;
                                    up.ExecuteNonQuery();
                                }

                                if (delta > 0)
                                {
                                    // apply inbound stock for positive delta
                                    using (var st = new SqlCommand(@"
MERGE dbo.Stock AS s
USING (SELECT @ShopId AS ShopId, @VariantId AS VariantId) AS src
ON s.ShopId=src.ShopId AND s.VariantId=src.VariantId
WHEN MATCHED THEN UPDATE SET OnHand = s.OnHand + @Qty
WHEN NOT MATCHED THEN INSERT (ShopId, VariantId, OnHand, Reserved) VALUES (@ShopId, @VariantId, @Qty, 0);", con, tx))
                                    {
                                        st.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId;
                                        st.Parameters.Add("@VariantId", SqlDbType.Int).Value = variantId;
                                        st.Parameters.Add("@Qty", SqlDbType.Decimal).Value = delta;
                                        st.ExecuteNonQuery();
                                    }

                                    using (var txn = new SqlCommand(@"
INSERT INTO dbo.StockTxn (ShopId, VariantId, TxnType, QtyDelta, UnitCost, RefTable, RefId, CreatedBy, Notes)
VALUES (@ShopId, @VariantId, 'RECEIVE', @Qty, @Cost, 'PurchaseOrder', @POId, @UserId, 'PO receive');", con, tx))
                                    {
                                        txn.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId;
                                        txn.Parameters.Add("@VariantId", SqlDbType.Int).Value = variantId;
                                        txn.Parameters.Add("@Qty", SqlDbType.Decimal).Value = delta;
                                        txn.Parameters.Add("@Cost", SqlDbType.Decimal).Value = cost;
                                        txn.Parameters.Add("@POId", SqlDbType.Int).Value = poId;
                                        txn.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                                        txn.ExecuteNonQuery();
                                    }
                                }
                                else
                                {
                                    // negative delta = reduce received (return to supplier or correction).
                                    // We'll post an 'ADJUST' with negative qty to keep audit trail.
                                    using (var st = new SqlCommand(@"
MERGE dbo.Stock AS s
USING (SELECT @ShopId AS ShopId, @VariantId AS VariantId) AS src
ON s.ShopId=src.ShopId AND s.VariantId=src.VariantId
WHEN MATCHED THEN UPDATE SET OnHand = s.OnHand + @Qty -- delta is negative
WHEN NOT MATCHED THEN INSERT (ShopId, VariantId, OnHand, Reserved) VALUES (@ShopId, @VariantId, @Qty, 0);", con, tx))
                                    {
                                        st.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId;
                                        st.Parameters.Add("@VariantId", SqlDbType.Int).Value = variantId;
                                        st.Parameters.Add("@Qty", SqlDbType.Decimal).Value = delta; // negative
                                        st.ExecuteNonQuery();
                                    }

                                    using (var txn = new SqlCommand(@"
INSERT INTO dbo.StockTxn (ShopId, VariantId, TxnType, QtyDelta, UnitCost, RefTable, RefId, CreatedBy, Notes)
VALUES (@ShopId, @VariantId, 'ADJUST', @Qty, @Cost, 'PurchaseOrder', @POId, @UserId, 'PO receive correction');", con, tx))
                                    {
                                        txn.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId;
                                        txn.Parameters.Add("@VariantId", SqlDbType.Int).Value = variantId;
                                        txn.Parameters.Add("@Qty", SqlDbType.Decimal).Value = delta; // negative
                                        txn.Parameters.Add("@Cost", SqlDbType.Decimal).Value = cost;
                                        txn.Parameters.Add("@POId", SqlDbType.Int).Value = poId;
                                        txn.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                                        txn.ExecuteNonQuery();
                                    }
                                }
                            }

                            if (newReceived < ordered) allReceived = false;
                        }

                        // Header status update
                        using (var cmd = new SqlCommand(allReceived
                            ? "UPDATE dbo.PurchaseOrder SET Status='RECEIVED', ReceivedAtUtc=SYSUTCDATETIME() WHERE POId=@POId"
                            : "UPDATE dbo.PurchaseOrder SET Status='PARTIAL' WHERE POId=@POId", con, tx))
                        {
                            cmd.Parameters.Add("@POId", SqlDbType.Int).Value = poId;
                            cmd.ExecuteNonQuery();
                        }

                        tx.Commit();
                        Toast(allReceived ? "PO fully received." : "PO partially received.");
                        BindLines();
                    LoadPOs();
                }
                }
            //}
            //catch (SqlException ex)
            //{
            //    if (ex.Number == 547)
            //        Toast("Reference error while receiving (check variants/PO).");
            //    else
            //        Toast("Error: " + ex.Message);
            //}
        }
    }
}
