using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using BoutiquePOS.Data; // adjust if your data namespace differs

namespace BoutiquePOS.Web
{
    public partial class Returns : Page
    {
        private const string VS_PENDING = "VS_PENDING";

        protected void Page_Init(object sender, EventArgs e)
        {
            // Ensure classic validators work (no unobtrusive dependency)
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                ResetAll();
                BindStatusAndTypeFilters();
                // Show Top 5 recent SALE orders by default
                BindRecentSales(true);
            }
        }

        #region Init / Helpers

        private void ResetAll()
        {
            hfOriginalSaleId.Value = "";
            hfReturnSaleId.Value = "";

            txtOriginalDocNo.Text = "";
            txtNotes.Text = "";
            lblOriginalSummary.Text = "";
            lblCustomer.Text = "";
            lblCreatedAt.Text = "";

            txtSearch.Text = "";
            txtReturnQty.Text = "";

            // Clear filters
            txtFilterDocNo.Text = "";
            txtFilterCustomer.Text = "";
            ddlFilterStatus.Items.Clear();
            ddlFilterType.Items.Clear();
            txtDateFrom.Text = "";
            txtDateTo.Text = "";
            txtMinAmount.Text = "";
            txtMaxAmount.Text = "";

            // Empty grids
            ViewState[VS_PENDING] = CreatePendingTable();
            BindPending();
            BindReturnable();

            SetTotals(0m, 0m, 0m, 0m);

            // Re-init materialize
            ScriptManager.RegisterStartupScript(this, GetType(), "init", "initM();", true);
        }

        private void BindStatusAndTypeFilters()
        {
            // Status list for SALE orders in this shop
            ddlFilterStatus.Items.Clear();
            ddlFilterStatus.Items.Add(new System.Web.UI.WebControls.ListItem("-- Any --", ""));
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT DISTINCT s.[Status]
FROM dbo.Sale s
WHERE s.ShopId=@ShopId AND ISNULL(s.[Status],'')<>'' AND s.[Type]='SALE'
ORDER BY s.[Status];", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@ShopId", GetShopId());
                using (SqlDataReader rd = cmd.ExecuteReader())
                    while (rd.Read())
                        ddlFilterStatus.Items.Add(new System.Web.UI.WebControls.ListItem(Convert.ToString(rd["Status"]), Convert.ToString(rd["Status"])));
            }

            // Type fixed to SALE (UI is disabled in .aspx)
            ddlFilterType.Items.Clear();
            ddlFilterType.Items.Add(new System.Web.UI.WebControls.ListItem("SALE", "SALE"));
            ddlFilterType.SelectedIndex = 0;
            ddlFilterType.Enabled = false;
        }

        private int GetShopId()
        {
            // 1) Session
            object v = Session["ShopId"];
            int x;
            if (v != null && int.TryParse(Convert.ToString(v), out x) && x > 0) return x;

            // 2) Try via RegisterId -> Register.ShopId
            int? registerId = GetNullableInt(Session["RegisterId"]);
            if (registerId.HasValue)
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand("SELECT ShopId FROM dbo.Register WHERE RegisterId=@r", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@r", registerId.Value);
                    object shop = cmd.ExecuteScalar();
                    if (shop != null && shop != DBNull.Value && int.TryParse(Convert.ToString(shop), out x) && x > 0)
                    {
                        Session["ShopId"] = x;
                        return x;
                    }
                }
            }

            // 3) Fallback: first active shop (keeps dev boxes usable)
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT TOP 1 ShopId FROM dbo.Shop WHERE IsActive=1 ORDER BY ShopId", con))
            {
                Db.EnsureOpen(con);
                object shop = cmd.ExecuteScalar();
                if (shop != null && shop != DBNull.Value && int.TryParse(Convert.ToString(shop), out x) && x > 0)
                {
                    Session["ShopId"] = x;
                    return x;
                }
            }

            return 0;
        }

        private int? GetNullableInt(object v)
        {
            if (v == null || v == DBNull.Value) return null;
            int x; if (int.TryParse(Convert.ToString(v), out x)) return x; return null;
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

        #endregion

        #region Recent Sales (always Top 5), filters, select-to-load

        protected void btnApplyFilters_Click(object sender, EventArgs e)
        {
            // Filtered list but still Top 5
            BindRecentSales(false);
        }

        protected void btnResetFilters_Click(object sender, EventArgs e)
        {
            txtFilterDocNo.Text = "";
            txtFilterCustomer.Text = "";
            if (ddlFilterStatus.Items.Count > 0) ddlFilterStatus.SelectedIndex = 0;
            txtDateFrom.Text = "";
            txtDateTo.Text = "";
            txtMinAmount.Text = "";
            txtMaxAmount.Text = "";
            BindRecentSales(true); // default Top 5
        }

        private void BindRecentSales(bool defaultTop)
        {
            int shopId = GetShopId();

            string doc = txtFilterDocNo.Text.Trim();
            string cust = txtFilterCustomer.Text.Trim();
            string status = ddlFilterStatus.SelectedValue;

            DateTime dtFrom, dtTo;
            DateTime? dateFrom = DateTime.TryParse(txtDateFrom.Text.Trim(), out dtFrom) ? (DateTime?)dtFrom : null;
            DateTime? dateTo = DateTime.TryParse(txtDateTo.Text.Trim(), out dtTo) ? (DateTime?)dtTo : null;

            decimal minAmtVal, maxAmtVal;
            decimal? minAmt = decimal.TryParse(txtMinAmount.Text.Trim(), out minAmtVal) ? (decimal?)minAmtVal : null;
            decimal? maxAmt = decimal.TryParse(txtMaxAmount.Text.Trim(), out maxAmtVal) ? (decimal?)maxAmtVal : null;

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP (5)
    s.SaleId, s.DocNo, s.[Type], s.[Status], s.Total,
    CONVERT(nvarchar(19), s.CreatedAtUtc, 120) AS CreatedAt,
    ISNULL(c.FirstName + ' ' + c.LastName, 'Walk-in') AS CustomerName
FROM dbo.Sale s
LEFT JOIN dbo.Customer c ON c.CustomerId = s.CustomerId
WHERE s.ShopId = @ShopId
  AND s.[Type] = 'SALE'
  AND (@Doc = '' OR s.DocNo LIKE @DocLike)
  AND (@Status = '' OR s.[Status] = @Status)
  AND (@From IS NULL OR s.CreatedAtUtc >= @From)
  AND (@To   IS NULL OR s.CreatedAtUtc <  DATEADD(DAY, 1, @To))
  AND (@Min  IS NULL OR s.Total >= @Min)
  AND (@Max  IS NULL OR s.Total <= @Max)
  AND (@Cust = '' OR ISNULL(c.FirstName,'') LIKE @CustLike OR ISNULL(c.LastName,'') LIKE @CustLike
                   OR ISNULL(c.Phone,'') LIKE @CustLike OR ISNULL(c.Email,'') LIKE @CustLike)
ORDER BY s.CreatedAtUtc DESC;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@ShopId", shopId);
                cmd.Parameters.AddWithValue("@Doc", doc);
                cmd.Parameters.AddWithValue("@DocLike", "%" + doc + "%");
                cmd.Parameters.AddWithValue("@Status", status ?? "");
                cmd.Parameters.AddWithValue("@From", (object)dateFrom ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@To", (object)dateTo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Min", (object)minAmt ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Max", (object)maxAmt ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Cust", cust);
                cmd.Parameters.AddWithValue("@CustLike", "%" + cust + "%");

                DataTable dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                gvRecentSales.DataSource = dt;
                gvRecentSales.DataBind();
            }

            lblRecentCaption.Text = defaultTop ? "Top 5 (latest)" : "Filtered (Top 5)";
            if (gvRecentSales.Rows.Count == 0)
            {
                lblRecentInfo.Text = defaultTop ? "No recent sales found for this shop." : "No sales match the applied filters.";
            }
            else lblRecentInfo.Text = "";
        }

        protected void gvRecentSales_RowCommand(object sender, System.Web.UI.WebControls.GridViewCommandEventArgs e)
        {
            if (e.CommandName == "selectRow")
            {
                int rowIndex = Convert.ToInt32(e.CommandArgument);
                int saleId = Convert.ToInt32(gvRecentSales.DataKeys[rowIndex].Values["SaleId"]);
                string docNo = Convert.ToString(gvRecentSales.DataKeys[rowIndex].Values["DocNo"]);

                // Fill header immediately
                txtOriginalDocNo.Text = docNo;
                btnLoadSale_Click(sender, EventArgs.Empty); // reuse loader
                Toast("Loaded sale " + docNo + " into Return header.");
            }
        }

        #endregion

        #region Load original sale + returnable lines (auto-fill qty)

        protected void btnNew_Click(object sender, EventArgs e)
        {
            ResetAll();
            BindStatusAndTypeFilters();
            BindRecentSales(true);
        }

        protected void btnLoadSale_Click(object sender, EventArgs e)
        {
            Page.Validate("vgLoad"); if (!Page.IsValid) return;

            string docNo = txtOriginalDocNo.Text.Trim();
            int shopId = GetShopId();
            if (shopId <= 0) { Toast("No Shop loaded in session."); return; }

            // Load the header for SALE only
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 1 s.SaleId, s.DocNo, s.CreatedAtUtc, s.CustomerId, s.Total, s.Status
FROM dbo.Sale s
WHERE s.ShopId = @ShopId AND s.DocNo = @DocNo AND s.[Type] = 'SALE';", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@ShopId", shopId);
                cmd.Parameters.AddWithValue("@DocNo", docNo);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        hfOriginalSaleId.Value = Convert.ToString(rd["SaleId"]);
                        lblOriginalSummary.Text = "DocNo " + Convert.ToString(rd["DocNo"]) +
                                                  " | Status " + Convert.ToString(rd["Status"]) +
                                                  " | Total " + Convert.ToDecimal(rd["Total"]).ToString("0.##");
                        lblCreatedAt.Text = Convert.ToDateTime(rd["CreatedAtUtc"]).ToString("yyyy-MM-dd HH:mm") + " UTC";
                        object custId = rd["CustomerId"];
                        lblCustomer.Text = custId == DBNull.Value ? "(Walk-in)" : ("Customer #" + Convert.ToString(custId));
                    }
                    else
                    {
                        hfOriginalSaleId.Value = "";
                        Toast("Original sale not found.");
                    }
                }
            }

            // Clear pending + bind returnable for this sale
            ViewState[VS_PENDING] = CreatePendingTable();
            BindPending();
            BindReturnable();
            RecalcTotals();
        }

        private void BindReturnable()
        {
            DataTable dt = new DataTable();
            if (string.IsNullOrEmpty(hfOriginalSaleId.Value))
            {
                gvReturnable.DataSource = dt;
                gvReturnable.DataBind();
                return;
            }

            string q = txtSearch.Text.Trim();

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT v.SaleLineId,
       v.OriginalSaleId,
       v.VariantId,
       v.SoldQty,
       v.AlreadyReturnedQty,
       v.ReturnableQty,
       (pv.VariantSku + ' | ' + ISNULL(pv.Barcode,'') + ' | Sold @ ' + CONVERT(nvarchar(30), sl.UnitPrice)) AS Display
FROM dbo.vSaleLineReturnable v
JOIN dbo.SaleLine sl ON sl.SaleLineId = v.SaleLineId
JOIN dbo.ProductVariant pv ON pv.VariantId = v.VariantId
WHERE v.OriginalSaleId = @SaleId
  AND (@q = '' OR pv.VariantSku LIKE @like OR ISNULL(pv.Barcode,'') LIKE @like)
ORDER BY v.SaleLineId DESC;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@SaleId", Convert.ToInt32(hfOriginalSaleId.Value));
                cmd.Parameters.AddWithValue("@q", q);
                cmd.Parameters.AddWithValue("@like", "%" + q + "%");

                new SqlDataAdapter(cmd).Fill(dt);
                gvReturnable.DataSource = dt;
                gvReturnable.DataBind();
            }
        }

        protected void txtSearch_TextChanged(object sender, EventArgs e) { BindReturnable(); }

        protected void gvReturnable_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            gvReturnable.PageIndex = e.NewPageIndex; BindReturnable();
        }

        // Auto-fill Qty with ReturnableQty on select
        protected void gvReturnable_RowCommand(object sender, System.Web.UI.WebControls.GridViewCommandEventArgs e)
        {
            if (e.CommandName == "selectRow")
            {
                int rowIndex = Convert.ToInt32(e.CommandArgument);

                // Capture returnable amount from DataKeys
                decimal left = 0m;
                object k = gvReturnable.DataKeys[rowIndex].Values["ReturnableQty"];
                if (k != null && k != DBNull.Value) decimal.TryParse(Convert.ToString(k), out left);

                // Auto-fill the qty box
                txtReturnQty.Text = left.ToString("0.####");

                // Store the selected line id for Add
                int saleLineId = Convert.ToInt32(gvReturnable.DataKeys[rowIndex].Values["SaleLineId"]);
                ViewState["SelectedReturnableLineId"] = saleLineId;

                Toast("Line selected. Qty auto-filled with remaining " + left.ToString("0.####") + ".");
            }
        }

        #endregion

        #region Pending list, totals, save

        private DataTable CreatePendingTable()
        {
            var dt = new DataTable();
            dt.Columns.Add("TempId", typeof(int));
            dt.Columns.Add("SaleLineId", typeof(int));
            dt.Columns.Add("VariantId", typeof(int));
            dt.Columns.Add("Qty", typeof(decimal));
            dt.Columns.Add("UnitPrice", typeof(decimal));
            dt.Columns.Add("DiscountPct", typeof(decimal));
            dt.Columns.Add("DiscountAmount", typeof(decimal));
            dt.Columns.Add("TaxRateId", typeof(int));
            dt.Columns.Add("TaxAmount", typeof(decimal));
            dt.Columns.Add("LineTotal", typeof(decimal));
            dt.Columns.Add("OriginalSaleLineId", typeof(int));
            dt.Columns.Add("Display", typeof(string));
            return dt;
        }

        private DataTable PendingTable
        {
            get
            {
                if (ViewState[VS_PENDING] == null) ViewState[VS_PENDING] = CreatePendingTable();
                return (DataTable)ViewState[VS_PENDING];
            }
        }

        protected void btnAdd_Click(object sender, EventArgs e)
        {
            Page.Validate("vgAdd"); if (!Page.IsValid) return;
            if (ViewState["SelectedReturnableLineId"] == null) { Toast("Select a line from Returnable Lines first."); return; }

            decimal qty;
            if (!decimal.TryParse(txtReturnQty.Text.Trim(), out qty) || qty <= 0m) { Toast("Enter a positive Qty to return."); return; }

            int saleLineId = Convert.ToInt32(ViewState["SelectedReturnableLineId"]);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
;WITH src AS (
    SELECT TOP 1 v.SaleLineId, v.ReturnableQty, v.VariantId, sl.UnitPrice, sl.DiscountPct, sl.DiscountAmount, sl.TaxRateId, sl.TaxAmount,
           (pv.VariantSku + ' | ' + ISNULL(pv.Barcode,'')) AS Display
    FROM dbo.vSaleLineReturnable v
    JOIN dbo.SaleLine sl ON sl.SaleLineId = v.SaleLineId
    JOIN dbo.ProductVariant pv ON pv.VariantId = v.VariantId
    WHERE v.SaleLineId = @SaleLineId
)
SELECT * FROM src;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@SaleLineId", saleLineId);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) { Toast("Selected line not returnable."); return; }

                    decimal left = Convert.ToDecimal(rd["ReturnableQty"]);
                    if (qty > left) { Toast("Cannot return more than remaining (" + left.ToString("0.####") + ")."); return; }

                    DataTable dt = PendingTable;
                    DataRow r = dt.NewRow();
                    r["TempId"] = dt.Rows.Count + 1;
                    r["SaleLineId"] = Convert.ToInt32(rd["SaleLineId"]);
                    r["VariantId"] = Convert.ToInt32(rd["VariantId"]);
                    r["Qty"] = qty;
                    r["UnitPrice"] = Convert.ToDecimal(rd["UnitPrice"]);
                    r["DiscountPct"] = Convert.ToDecimal(rd["DiscountPct"]);
                    r["DiscountAmount"] = Convert.ToDecimal(rd["DiscountAmount"]);
                    r["TaxRateId"] = rd["TaxRateId"] == DBNull.Value ? (object)DBNull.Value : Convert.ToInt32(rd["TaxRateId"]);
                    r["TaxAmount"] = Convert.ToDecimal(rd["TaxAmount"]);
                    decimal unitPrice = Convert.ToDecimal(r["UnitPrice"]);
                    decimal discPct = Convert.ToDecimal(r["DiscountPct"]);
                    if (discPct > 1m && discPct <= 100m) discPct = discPct / 100m;
                    decimal lineSubtotal = unitPrice * qty;
                    decimal lineDiscount = Math.Round(lineSubtotal * discPct, 4);
                    decimal originalTax = Convert.ToDecimal(rd["TaxAmount"]);
                    decimal originalQty = GetOriginalLineQty(Convert.ToInt32(rd["SaleLineId"]));
                    decimal unitTax = originalQty != 0m ? (originalTax / originalQty) : 0m;
                    decimal lineTax = Math.Round(unitTax * qty, 4);
                    decimal lineTotal = Math.Round((lineSubtotal - lineDiscount) + lineTax, 4);

                    r["LineTotal"] = lineTotal;
                    r["OriginalSaleLineId"] = Convert.ToInt32(rd["SaleLineId"]);
                    r["Display"] = Convert.ToString(rd["Display"]);
                    dt.Rows.Add(r);
                    ViewState[VS_PENDING] = dt;
                }
            }

            txtReturnQty.Text = "";
            BindPending();
            RecalcTotals();
            Toast("Added to return.");
        }

        private decimal GetOriginalLineQty(int saleLineId)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT Qty FROM dbo.SaleLine WHERE SaleLineId=@id", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@id", saleLineId);
                object v = cmd.ExecuteScalar();
                if (v == null || v == DBNull.Value) return 0m;
                return Convert.ToDecimal(v);
            }
        }

        private void BindPending()
        {
            gvPending.DataSource = PendingTable;
            gvPending.DataBind();
        }

        protected void gvPending_RowCommand(object sender, System.Web.UI.WebControls.GridViewCommandEventArgs e)
        {
            if (e.CommandName == "removeRow")
            {
                int rowIndex = Convert.ToInt32(e.CommandArgument);
                int tempId = Convert.ToInt32(gvPending.DataKeys[rowIndex].Value);
                DataTable dt = PendingTable;
                for (int i = dt.Rows.Count - 1; i >= 0; i--)
                    if (Convert.ToInt32(dt.Rows[i]["TempId"]) == tempId) dt.Rows.RemoveAt(i);
                ViewState[VS_PENDING] = dt;
                BindPending();
                RecalcTotals();
            }
        }

        private void RecalcTotals()
        {
            decimal subtotal = 0m, tax = 0m, discount = 0m, total = 0m;
            foreach (DataRow r in PendingTable.Rows)
            {
                decimal unitPrice = Convert.ToDecimal(r["UnitPrice"]);
                decimal qty = Convert.ToDecimal(r["Qty"]);
                decimal discPct = Convert.ToDecimal(r["DiscountPct"]);
                if (discPct > 1m && discPct <= 100m) discPct = discPct / 100m;

                decimal lineSub = unitPrice * qty;
                decimal lineDisc = Math.Round(lineSub * discPct, 4);

                // proportional tax by original line qty
                decimal originalTax = Convert.ToDecimal(r["TaxAmount"]);
                decimal originalQty = GetOriginalLineQty(Convert.ToInt32(r["OriginalSaleLineId"]));
                decimal unitTax = originalQty != 0m ? (originalTax / originalQty) : 0m;
                decimal lineTax = Math.Round(unitTax * qty, 4);

                decimal lineTotal = Math.Round((lineSub - lineDisc) + lineTax, 4);

                subtotal += lineSub;
                discount += lineDisc;
                tax += lineTax;
                total += lineTotal;
            }
            // Shown total is refund (negative)
            SetTotals(subtotal, discount, tax, -total);
        }

        private void SetTotals(decimal subtotal, decimal discount, decimal tax, decimal total)
        {
            lblSubtotal.Text = subtotal.ToString("0.00");
            lblDiscount.Text = discount.ToString("0.00");
            lblTax.Text = tax.ToString("0.00");
            lblTotal.Text = total.ToString("0.00");
        }

        protected void btnSaveReturn_Click(object sender, EventArgs e)
        {
            if (PendingTable.Rows.Count == 0) { Toast("No items to return."); return; }
            if (string.IsNullOrEmpty(hfOriginalSaleId.Value)) { Toast("Load an original sale first."); return; }

            int shopId = GetShopId();
            int? registerId = GetNullableInt(Session["RegisterId"]);
            int? cashierId = GetNullableInt(Session["UserId"]);
            int originalSaleId = Convert.ToInt32(hfOriginalSaleId.Value);
            string notes = txtNotes.Text.Trim();

            // Totals from pending rows
            decimal subtotal = 0m, discount = 0m, tax = 0m, total = 0m;
            foreach (DataRow r in PendingTable.Rows)
            {
                decimal unitPrice = Convert.ToDecimal(r["UnitPrice"]);
                decimal qty = Convert.ToDecimal(r["Qty"]);
                decimal discPct = Convert.ToDecimal(r["DiscountPct"]);
                if (discPct > 1m && discPct <= 100m) discPct = discPct / 100m;

                decimal lineSub = unitPrice * qty;
                decimal lineDisc = Math.Round(lineSub * discPct, 4);

                decimal originalTax = Convert.ToDecimal(r["TaxAmount"]);
                decimal originalQty = GetOriginalLineQty(Convert.ToInt32(r["OriginalSaleLineId"]));
                decimal unitTax = originalQty != 0m ? (originalTax / originalQty) : 0m;
                decimal lineTax = Math.Round(unitTax * qty, 4);

                decimal lineTotal = Math.Round((lineSub - lineDisc) + lineTax, 4);

                subtotal += lineSub;
                discount += lineDisc;
                tax += lineTax;
                total += lineTotal;
            }

            decimal refundTotal = -1m * total;  // Sale.Total for RETURN is negative
            decimal amountPaid = -refundTotal;  // payout to customer (positive)
            decimal balanceDue = 0m;

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                SqlTransaction tx = con.BeginTransaction();

                try
                {
                    // Doc no via DocSequence (prefix defaults exist)
                    string docNo = GetNextDocNo(con, tx, shopId);

                    int saleId;
                    using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.Sale
(ShopId, RegisterId, CashierId, CustomerId, DocNo, [Type], [Status],
 Subtotal, DiscountTotal, TaxTotal, Total, AmountPaid, BalanceDue,
 ReturnForSaleId, Notes, CreatedAtUtc, CompletedAtUtc)
SELECT
 @ShopId, @RegisterId, @CashierId, s.CustomerId, @DocNo, 'RETURN', 'COMPLETED',
 @Subtotal, @Discount, @Tax, @Total, @AmountPaid, @BalanceDue,
 @ReturnForSaleId, @Notes, SYSUTCDATETIME(), SYSUTCDATETIME()
FROM dbo.Sale s WHERE s.SaleId=@ReturnForSaleId;
SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
                    {
                        cmd.Parameters.AddWithValue("@ShopId", shopId);
                        cmd.Parameters.AddWithValue("@RegisterId", (object)registerId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@CashierId", (object)cashierId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@DocNo", docNo);
                        cmd.Parameters.AddWithValue("@Subtotal", -subtotal);
                        cmd.Parameters.AddWithValue("@Discount", -discount);
                        cmd.Parameters.AddWithValue("@Tax", -tax);
                        cmd.Parameters.AddWithValue("@Total", refundTotal);
                        cmd.Parameters.AddWithValue("@AmountPaid", amountPaid);
                        cmd.Parameters.AddWithValue("@BalanceDue", balanceDue);
                        cmd.Parameters.AddWithValue("@ReturnForSaleId", originalSaleId);
                        cmd.Parameters.AddWithValue("@Notes", (object)notes ?? DBNull.Value);
                        saleId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    hfReturnSaleId.Value = saleId.ToString();

                    // Lines (negative qty/amounts)
                    foreach (DataRow r in PendingTable.Rows)
                    {
                        int variantId = Convert.ToInt32(r["VariantId"]);
                        decimal qty = Convert.ToDecimal(r["Qty"]);
                        decimal unitPrice = Convert.ToDecimal(r["UnitPrice"]);
                        decimal discPct = Convert.ToDecimal(r["DiscountPct"]);
                        if (discPct > 1m && discPct <= 100m) discPct = discPct / 100m;

                        decimal lineSub = unitPrice * qty;
                        decimal lineDisc = Math.Round(lineSub * discPct, 4);

                        decimal originalTax = Convert.ToDecimal(r["TaxAmount"]);
                        decimal originalQty = GetOriginalLineQty(Convert.ToInt32(r["OriginalSaleLineId"]));
                        decimal unitTax = originalQty != 0m ? (originalTax / originalQty) : 0m;
                        decimal lineTax = Math.Round(unitTax * qty, 4);

                        decimal lineTotal = Math.Round((lineSub - lineDisc) + lineTax, 4);

                        using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.SaleLine
(SaleId, VariantId, Qty, UnitPrice, DiscountPct, DiscountAmount, TaxRateId, TaxAmount, LineTotal, ParentSaleLineId, OriginalSaleLineId)
VALUES
(@SaleId, @VariantId, @Qty, @UnitPrice, @DiscountPct, @DiscountAmount, @TaxRateId, @TaxAmount, @LineTotal, NULL, @OriginalSaleLineId);", con, tx))
                        {
                            cmd.Parameters.AddWithValue("@SaleId", Convert.ToInt32(hfReturnSaleId.Value));
                            cmd.Parameters.AddWithValue("@VariantId", variantId);
                            cmd.Parameters.AddWithValue("@Qty", -qty); // return = negative qty
                            cmd.Parameters.AddWithValue("@UnitPrice", unitPrice);
                            cmd.Parameters.AddWithValue("@DiscountPct", discPct);
                            cmd.Parameters.AddWithValue("@DiscountAmount", -lineDisc);
                            cmd.Parameters.AddWithValue("@TaxRateId", r["TaxRateId"] == DBNull.Value ? (object)DBNull.Value : Convert.ToInt32(r["TaxRateId"]));
                            cmd.Parameters.AddWithValue("@TaxAmount", -(Math.Round(unitTax * qty, 4)));
                            cmd.Parameters.AddWithValue("@LineTotal", -lineTotal);
                            cmd.Parameters.AddWithValue("@OriginalSaleLineId", Convert.ToInt32(r["OriginalSaleLineId"]));
                            cmd.ExecuteNonQuery();
                        }
                    }

                    // Audit (best effort)
                    TryAudit(con, tx, cashierId, shopId, "RETURN_CREATE", "Sale", Convert.ToInt32(hfReturnSaleId.Value), "Return for SaleId " + originalSaleId);

                    tx.Commit();

                    Toast("Return saved. DocNo: " + GetReturnDoc(con, Convert.ToInt32(hfReturnSaleId.Value)));

                    // Reset cart, refresh lists
                    ViewState[VS_PENDING] = CreatePendingTable();
                    BindPending();
                    RecalcTotals();
                    BindReturnable();
                    BindRecentSales(true);
                }
                catch (SqlException ex)
                {
                    tx.Rollback();
                    if (ex.Number == 2627 || ex.Number == 2601) Toast("Duplicate Doc No. Please retry.");
                    else Toast("Save failed: " + ex.Message);
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    Toast("Save failed: " + ex.Message);
                }
            }
        }

        private string GetNextDocNo(SqlConnection con, SqlTransaction tx, int shopId)
        {
            using (SqlCommand cmd = new SqlCommand(@"
IF NOT EXISTS (SELECT 1 FROM dbo.DocSequence WITH (UPDLOCK, HOLDLOCK) WHERE ShopId=@ShopId)
    INSERT INTO dbo.DocSequence (ShopId, Prefix, LastNumber) VALUES (@ShopId, 'R', 0);
UPDATE dbo.DocSequence SET LastNumber = LastNumber + 1 WHERE ShopId=@ShopId;
SELECT Prefix + CONVERT(nvarchar(20), LastNumber) FROM dbo.DocSequence WHERE ShopId=@ShopId;", con, tx))
            {
                cmd.Parameters.AddWithValue("@ShopId", shopId);
                return Convert.ToString(cmd.ExecuteScalar());
            }
        }

        private string GetReturnDoc(SqlConnection con, int saleId)
        {
            using (SqlCommand cmd = new SqlCommand("SELECT DocNo FROM dbo.Sale WHERE SaleId=@id", con))
            {
                cmd.Parameters.AddWithValue("@id", saleId);
                object v = cmd.ExecuteScalar();
                return v == null ? "" : Convert.ToString(v);
            }
        }

        private void TryAudit(SqlConnection con, SqlTransaction tx, int? userId, int shopId, string action, string entity, int entityId, string details)
        {
            try
            {
                using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.AuditLog (UserId, ShopId, [Action], [Entity], EntityId, Details, CreatedAtUtc)
VALUES (@UserId, @ShopId, @Action, @Entity, @EntityId, @Details, SYSUTCDATETIME());", con, tx))
                {
                    cmd.Parameters.AddWithValue("@UserId", (object)userId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ShopId", shopId);
                    cmd.Parameters.AddWithValue("@Action", action);
                    cmd.Parameters.AddWithValue("@Entity", entity);
                    cmd.Parameters.AddWithValue("@EntityId", entityId);
                    cmd.Parameters.AddWithValue("@Details", (object)details ?? DBNull.Value);
                    cmd.ExecuteNonQuery();
                }
            }
            catch { /* best-effort logging */ }
        }

        #endregion
    }
}
