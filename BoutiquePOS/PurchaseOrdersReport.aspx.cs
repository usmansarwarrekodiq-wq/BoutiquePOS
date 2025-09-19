using BoutiquePOS.Data;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Image = iTextSharp.text.Image;

namespace BoutiquePOS.Web.Reports
{
    public partial class PurchaseOrdersReport : System.Web.UI.Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                SetDefaultDates();
                BindShops();
                BindSuppliers();
                BindStatuses();
                BindGrids();
            }
        }

        private void SetDefaultDates()
        {
            var todayUtc = DateTime.UtcNow.Date;
            txtFrom.Text = todayUtc.AddDays(-6).ToString("yyyy-MM-dd");
            txtTo.Text = todayUtc.ToString("yyyy-MM-dd");
        }

        /* ============================
           ======= Bind filters =======
           ============================ */

        private void BindShops()
        {
            ddlShop.Items.Clear();
            ddlShop.Items.Add(new System.Web.UI.WebControls.ListItem("(Any)", ""));
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand("SELECT ShopId, Name FROM dbo.Shop WHERE IsActive=1 ORDER BY Name", con))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                        ddlShop.Items.Add(new System.Web.UI.WebControls.ListItem(Convert.ToString(rd["Name"]), Convert.ToString(rd["ShopId"])));
                }
            }
        }

        private void BindSuppliers()
        {
            ddlSupplier.Items.Clear();
            ddlSupplier.Items.Add(new System.Web.UI.WebControls.ListItem("(Any)", ""));
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand("SELECT SupplierId, Name FROM dbo.Supplier WHERE IsActive=1 ORDER BY Name", con))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                        ddlSupplier.Items.Add(new System.Web.UI.WebControls.ListItem(Convert.ToString(rd["Name"]), Convert.ToString(rd["SupplierId"])));
                }
            }
        }

        private void BindStatuses()
        {
            ddlStatus.Items.Clear();
            ddlStatus.Items.Add(new System.Web.UI.WebControls.ListItem("(Any)", ""));
            // If you have a lookup table, populate from it instead:
            ddlStatus.Items.Add(new System.Web.UI.WebControls.ListItem("OPEN", "OPEN"));
            ddlStatus.Items.Add(new System.Web.UI.WebControls.ListItem("RECEIVED", "RECEIVED"));
            ddlStatus.Items.Add(new System.Web.UI.WebControls.ListItem("CANCELLED", "CANCELLED"));
        }

        protected void ddlShop_SelectedIndexChanged(object sender, EventArgs e)
        {
            // If suppliers are shop-scoped, re-bind here accordingly.
        }

        /* ============================
           ======= Grid Binding =======
           ============================ */

        protected void btnApply_Click(object sender, EventArgs e)
        {
            gvOrders.PageIndex = 0;
            gvSupPerf.PageIndex = 0;
            BindGrids();
            Toast("Filters applied.");
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            ddlShop.SelectedIndex = 0;
            ddlSupplier.SelectedIndex = 0;
            ddlStatus.SelectedIndex = 0;
            txtSearch.Text = string.Empty;
            SetDefaultDates();
            gvOrders.PageIndex = 0;
            gvSupPerf.PageIndex = 0;
            BindGrids();
            Toast("Filters cleared.");
        }

        protected void gvOrders_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvOrders.PageIndex = e.NewPageIndex;
            BindOrdersGrid();
        }

        protected void gvSupPerf_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvSupPerf.PageIndex = e.NewPageIndex;
            BindSupplierPerfGrid();
        }

        protected void gv_DataBound(object sender, EventArgs e)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "reinit", "initMaterialize();", true);
        }

        private void BindGrids()
        {
            BindOrdersGrid();
            BindSupplierPerfGrid();
        }

        /* ============= Orders (A) ============= */

        private bool TryGetDateRangeUtc(out DateTime fromUtc, out DateTime toUtcEnd)
        {
            DateTime from, to;
            if (!DateTime.TryParseExact(txtFrom.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out from) ||
                !DateTime.TryParseExact(txtTo.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out to))
            {
                fromUtc = DateTime.UtcNow.Date.AddDays(-6);
                toUtcEnd = DateTime.UtcNow.Date.AddDays(1);
                return false;
            }
            fromUtc = new DateTime(from.Year, from.Month, from.Day, 0, 0, 0, DateTimeKind.Utc);
            toUtcEnd = new DateTime(to.Year, to.Month, to.Day, 0, 0, 0, DateTimeKind.Utc).AddDays(1);
            return true;
        }

        private string BuildOrdersSql()
        {
            // Header-level view (1 row per PO) with aggregates from lines
            var sb = new StringBuilder();
            sb.AppendLine(@"
SELECT 
    po.PurchaseOrderId,
    po.PONumber,
    po.CreatedAtUtc,
    sh.Name AS ShopName,
    sup.Name AS SupplierName,
    po.Status,
    po.ExpectedAtUtc,
    po.ReceivedAtUtc,
    COUNT(pol.PurchaseOrderLineId) AS Lines,
    SUM(pol.QtyOrdered) AS QtyOrdered,
    SUM(ISNULL(pol.QtyReceived,0)) AS QtyReceived,
    SUM(pol.UnitCost * ISNULL(pol.QtyOrdered,0)) AS TotalCost,
    po.Note
FROM dbo.PurchaseOrder po
JOIN dbo.Shop sh     ON sh.ShopId = po.ShopId
JOIN dbo.Supplier sup ON sup.SupplierId = po.SupplierId
LEFT JOIN dbo.PurchaseOrderLine pol ON pol.PurchaseOrderId = po.PurchaseOrderId
WHERE po.CreatedAtUtc >= @FromUtc AND po.CreatedAtUtc < @ToUtcEnd");
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) sb.Append(" AND po.ShopId=@ShopId");
            if (!string.IsNullOrEmpty(ddlSupplier.SelectedValue)) sb.Append(" AND po.SupplierId=@SupplierId");
            if (!string.IsNullOrEmpty(ddlStatus.SelectedValue)) sb.Append(" AND po.Status=@Status");
            sb.AppendLine(@"
GROUP BY po.PurchaseOrderId, po.PONumber, po.CreatedAtUtc, sh.Name, sup.Name, po.Status, po.ExpectedAtUtc, po.ReceivedAtUtc, po.Note
ORDER BY po.CreatedAtUtc DESC, po.PurchaseOrderId DESC");
            return sb.ToString();
        }

        private void BindOrdersParams(SqlCommand cmd, DateTime fromUtc, DateTime toUtcEnd)
        {
            cmd.Parameters.Add("@FromUtc", SqlDbType.DateTime2).Value = fromUtc;
            cmd.Parameters.Add("@ToUtcEnd", SqlDbType.DateTime2).Value = toUtcEnd;
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(ddlShop.SelectedValue);
            if (!string.IsNullOrEmpty(ddlSupplier.SelectedValue))
                cmd.Parameters.Add("@SupplierId", SqlDbType.Int).Value = Convert.ToInt32(ddlSupplier.SelectedValue);
            if (!string.IsNullOrEmpty(ddlStatus.SelectedValue))
                cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = ddlStatus.SelectedValue;
        }

        private void BindOrdersGrid()
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd)) Toast("Invalid dates; using defaults.");

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildOrdersSql(), con))
                {
                    BindOrdersParams(cmd, fromUtc, toUtcEnd);
                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);

                    // simple LIKE on PO number / Note
                    var view = dt.DefaultView;
                    var q = (txtSearch.Text ?? string.Empty).Trim();
                    if (q.Length > 0)
                    {
                        q = q.Replace("'", "''");
                        view.RowFilter = string.Format("Convert(PONumber, 'System.String') LIKE '%{0}%' OR Note LIKE '%{0}%'", q);
                    }

                    gvOrders.DataSource = view;
                    gvOrders.DataBind();
                }
            }
        }

        /* ======= Supplier Performance (B) ======= */

        private string BuildSupplierPerfSql()
        {
            // Performance metrics per supplier across selected date range (based on PO CreatedAtUtc)
            // On-time: ReceivedAtUtc <= ExpectedAtUtc (and not null)
            var sb = new StringBuilder();
            sb.AppendLine(@"
WITH base AS (
    SELECT 
        po.PurchaseOrderId,
        po.SupplierId,
        sup.Name AS SupplierName,
        po.Status,
        po.CreatedAtUtc,
        po.ExpectedAtUtc,
        po.ReceivedAtUtc,
        SUM(pol.UnitCost * ISNULL(pol.QtyOrdered,0)) AS CostTotal,
        SUM(ISNULL(pol.QtyOrdered,0)) AS QtyOrdered,
        SUM(ISNULL(pol.QtyReceived,0)) AS QtyReceived
    FROM dbo.PurchaseOrder po
    JOIN dbo.Supplier sup ON sup.SupplierId = po.SupplierId
    LEFT JOIN dbo.PurchaseOrderLine pol ON pol.PurchaseOrderId = po.PurchaseOrderId
    WHERE po.CreatedAtUtc >= @FromUtc AND po.CreatedAtUtc < @ToUtcEnd");
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) sb.Append(" AND po.ShopId=@ShopId");
            if (!string.IsNullOrEmpty(ddlSupplier.SelectedValue)) sb.Append(" AND po.SupplierId=@SupplierId");
            if (!string.IsNullOrEmpty(ddlStatus.SelectedValue)) sb.Append(" AND po.Status=@Status");
            sb.AppendLine(@"
    GROUP BY po.PurchaseOrderId, po.SupplierId, sup.Name, po.Status, po.CreatedAtUtc, po.ExpectedAtUtc, po.ReceivedAtUtc
)
SELECT 
    b.SupplierName,
    COUNT(*) AS Orders,
    SUM(CASE WHEN b.Status='RECEIVED' THEN 1 ELSE 0 END) AS Received,
    SUM(CASE WHEN b.Status='RECEIVED' AND b.ReceivedAtUtc IS NOT NULL AND b.ExpectedAtUtc IS NOT NULL AND b.ReceivedAtUtc <= b.ExpectedAtUtc THEN 1 ELSE 0 END) AS OnTime,
    CASE WHEN SUM(CASE WHEN b.Status='RECEIVED' THEN 1 ELSE 0 END) = 0 THEN 0.0
         ELSE CAST(SUM(CASE WHEN b.Status='RECEIVED' AND b.ReceivedAtUtc IS NOT NULL AND b.ExpectedAtUtc IS NOT NULL AND b.ReceivedAtUtc <= b.ExpectedAtUtc THEN 1 ELSE 0 END) * 1.0
                   / SUM(CASE WHEN b.Status='RECEIVED' THEN 1 ELSE 0 END) AS DECIMAL(18,6)) END AS OnTimePct,
    AVG(CASE WHEN b.Status='RECEIVED' AND b.ReceivedAtUtc IS NOT NULL THEN DATEDIFF(DAY, b.CreatedAtUtc, b.ReceivedAtUtc) END) AS AvgLeadDays,
    SUM(b.CostTotal) AS TotalCost,
    SUM(b.QtyOrdered) AS QtyOrdered,
    SUM(b.QtyReceived) AS QtyReceived
FROM base b
GROUP BY b.SupplierName
ORDER BY b.SupplierName");
            return sb.ToString();
        }

        private void BindSupplierPerfParams(SqlCommand cmd, DateTime fromUtc, DateTime toUtcEnd)
        {
            cmd.Parameters.Add("@FromUtc", SqlDbType.DateTime2).Value = fromUtc;
            cmd.Parameters.Add("@ToUtcEnd", SqlDbType.DateTime2).Value = toUtcEnd;
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(ddlShop.SelectedValue);
            if (!string.IsNullOrEmpty(ddlSupplier.SelectedValue))
                cmd.Parameters.Add("@SupplierId", SqlDbType.Int).Value = Convert.ToInt32(ddlSupplier.SelectedValue);
            if (!string.IsNullOrEmpty(ddlStatus.SelectedValue))
                cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = ddlStatus.SelectedValue;
        }

        private void BindSupplierPerfGrid()
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd)) Toast("Invalid dates; using defaults.");
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildSupplierPerfSql(), con))
                {
                    BindSupplierPerfParams(cmd, fromUtc, toUtcEnd);
                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);
                    gvSupPerf.DataSource = dt;
                    gvSupPerf.DataBind();
                }
            }
        }

        /* =========================
           ========= Export ========
           ========================= */

        protected void btnCsv_Click(object sender, EventArgs e)
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd)) { Toast("Invalid date range."); return; }

            var dtOrders = GetTable(BuildOrdersSql(), cmd => BindOrdersParams(cmd, fromUtc, toUtcEnd));
            var dtPerf = GetTable(BuildSupplierPerfSql(), cmd => BindSupplierPerfParams(cmd, fromUtc, toUtcEnd));

            Response.Clear();
            Response.Buffer = true;
            Response.ContentType = "text/csv";
            Response.AddHeader("Content-Disposition", "attachment; filename=PurchaseOrders.csv");
            Response.Cache.SetCacheability(HttpCacheability.NoCache);

            // UTF-8 BOM
            Response.OutputStream.WriteByte(0xEF);
            Response.OutputStream.WriteByte(0xBB);
            Response.OutputStream.WriteByte(0xBF);

            // Section A
            WriteCsvLine(Response, new object[] { "Orders" });
            WriteCsvLine(Response, new object[] { "PO #", "Created (UTC)", "Shop", "Supplier", "Status", "Expected (UTC)", "Received (UTC)", "Lines", "Qty Ordered", "Qty Received", "Total Cost", "Note" });
            foreach (DataRow r in dtOrders.Rows)
                WriteCsvLine(Response, new object[] {
                    r["PONumber"], r["CreatedAtUtc"], r["ShopName"], r["SupplierName"], r["Status"],
                    r["ExpectedAtUtc"], r["ReceivedAtUtc"], r["Lines"], r["QtyOrdered"], r["QtyReceived"], r["TotalCost"], r["Note"]
                });
            Response.OutputStream.Write(Encoding.UTF8.GetBytes("\r\n"), 0, 2);

            // Section B
            WriteCsvLine(Response, new object[] { "Supplier Performance" });
            WriteCsvLine(Response, new object[] { "Supplier", "Orders", "Received", "On-Time", "On-Time %", "Avg Lead (days)", "Cost Total", "Qty Ordered", "Qty Received" });
            foreach (DataRow r in dtPerf.Rows)
                WriteCsvLine(Response, new object[] {
                    r["SupplierName"], r["Orders"], r["Received"], r["OnTime"], r["OnTimePct"], r["AvgLeadDays"], r["TotalCost"], r["QtyOrdered"], r["QtyReceived"]
                });

            Response.Flush();
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }

        protected void btnPdf_Click(object sender, EventArgs e) { ExportPdf(false); }
        protected void btnPrint_Click(object sender, EventArgs e) { ExportPdf(true); }

        private void ExportPdf(bool openInline)
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd)) { Toast("Invalid date range."); return; }

            var dtOrders = GetTable(BuildOrdersSql(), cmd => BindOrdersParams(cmd, fromUtc, toUtcEnd));
            var dtPerf = GetTable(BuildSupplierPerfSql(), cmd => BindSupplierPerfParams(cmd, fromUtc, toUtcEnd));

            // branding (ReceiptTemplate)
            string headerName = "Boutique";
            string address1 = "", address2 = "", phone = "", taxNo = "";
            byte[] logoBytes = null;
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(
                    "SELECT TOP 1 HeaderName, AddressLine1, AddressLine2, Phone, TaxRegNo, LogoImage FROM dbo.ReceiptTemplate WHERE IsDefault=1 ORDER BY ReceiptTemplateId DESC", con))
                using (var rd = cmd.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        headerName = SafeStr(rd["HeaderName"], headerName);
                        address1 = SafeStr(rd["AddressLine1"], "");
                        address2 = SafeStr(rd["AddressLine2"], "");
                        phone = SafeStr(rd["Phone"], "");
                        taxNo = SafeStr(rd["TaxRegNo"], "");
                        if (rd["LogoImage"] != DBNull.Value) logoBytes = (byte[])rd["LogoImage"];
                    }
                }
            }

            using (var ms = new MemoryStream())
            {
                var doc = new Document(PageSize.A4.Rotate(), 36f, 36f, 48f, 36f); // landscape: wide tables
                PdfWriter.GetInstance(doc, ms);
                doc.Open();

                // Header: logo + details
                var hdr = new PdfPTable(2) { WidthPercentage = 100f };
                hdr.SetWidths(new float[] { 1f, 3f });
                if (logoBytes != null && logoBytes.Length > 0)
                {
                    var img = Image.GetInstance(logoBytes); img.ScaleToFit(80f, 80f);
                    hdr.AddCell(new PdfPCell(img) { Border = Rectangle.NO_BORDER });
                }
                else hdr.AddCell(new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });

                var pTitle = new Paragraph(headerName, FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14f));
                var pInfo = new Paragraph(
                    (address1 ?? "") + (string.IsNullOrEmpty(address2) ? "" : "\n" + address2) +
                    (string.IsNullOrEmpty(phone) ? "" : "\n" + phone) +
                    (string.IsNullOrEmpty(taxNo) ? "" : "\nTax#: " + taxNo),
                    FontFactory.GetFont(FontFactory.HELVETICA, 9f));
                var cellInfo = new PdfPCell() { Border = Rectangle.NO_BORDER };
                cellInfo.AddElement(pTitle); cellInfo.AddElement(pInfo);
                hdr.AddCell(cellInfo);
                doc.Add(hdr);

                // Title + filter summary
                doc.Add(new Paragraph("Purchase Orders", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12f)) { SpacingBefore = 8f, SpacingAfter = 2f });
                var fsb = new StringBuilder();
                fsb.Append("Date (UTC): ").Append(txtFrom.Text).Append(" to ").Append(txtTo.Text);
                if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) fsb.Append(" | Shop: ").Append(ddlShop.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlSupplier.SelectedValue)) fsb.Append(" | Supplier: ").Append(ddlSupplier.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlStatus.SelectedValue)) fsb.Append(" | Status: ").Append(ddlStatus.SelectedItem.Text);
                doc.Add(new Paragraph(fsb.ToString(), FontFactory.GetFont(FontFactory.HELVETICA, 9f)) { SpacingAfter = 6f });

                /* Section A */
                doc.Add(new Paragraph("A) Orders", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10f)) { SpacingAfter = 4f });
                var tA = new PdfPTable(12) { WidthPercentage = 100f };
                tA.SetWidths(new float[] { 1.0f, 1.2f, 1.2f, 1.6f, 1.0f, 1.2f, 1.2f, .7f, 1.0f, 1.0f, 1.1f, 1.6f });
                AddHeader(tA, "PO #");
                AddHeader(tA, "Created (UTC)");
                AddHeader(tA, "Shop");
                AddHeader(tA, "Supplier");
                AddHeader(tA, "Status");
                AddHeader(tA, "Expected (UTC)");
                AddHeader(tA, "Received (UTC)");
                AddHeader(tA, "Lines", true);
                AddHeader(tA, "Qty Ord", true);
                AddHeader(tA, "Qty Rec", true);
                AddHeader(tA, "Total Cost", true);
                AddHeader(tA, "Note");

                int tLines = 0; decimal tQtyOrd = 0m, tQtyRec = 0m, tCost = 0m;
                foreach (DataRow r in dtOrders.Rows)
                {
                    AddCell(tA, SafeStr(r["PONumber"], ""));
                    AddCell(tA, SafeDate(r["CreatedAtUtc"]));
                    AddCell(tA, SafeStr(r["ShopName"], ""));
                    AddCell(tA, SafeStr(r["SupplierName"], ""));
                    AddCell(tA, SafeStr(r["Status"], ""));
                    AddCell(tA, SafeDate(r["ExpectedAtUtc"]));
                    AddCell(tA, SafeDate(r["ReceivedAtUtc"]));
                    int lines = SafeInt(r["Lines"]); tLines += lines; AddCellNum(tA, lines);
                    var qo = SafeDec(r["QtyOrdered"]); tQtyOrd += qo; AddCellNum(tA, qo);
                    var qr = SafeDec(r["QtyReceived"]); tQtyRec += qr; AddCellNum(tA, qr);
                    var ct = SafeDec(r["TotalCost"]); tCost += ct; AddCellNum(tA, ct);
                    AddCell(tA, SafeStr(r["Note"], ""));
                }
                var totLbl = new PdfPCell(new Phrase("Totals", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f)))
                { Colspan = 7, HorizontalAlignment = Element.ALIGN_RIGHT, BackgroundColor = BaseColor.LIGHT_GRAY };
                tA.AddCell(totLbl); AddCellNum(tA, tLines, true); AddCellNum(tA, tQtyOrd, true); AddCellNum(tA, tQtyRec, true); AddCellNum(tA, tCost, true); tA.AddCell(new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });
                doc.Add(tA);

                /* Section B */
                doc.Add(new Paragraph("B) Supplier Performance", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10f)) { SpacingBefore = 10f, SpacingAfter = 4f });
                var tB = new PdfPTable(9) { WidthPercentage = 100f };
                tB.SetWidths(new float[] { 2.0f, .9f, .9f, .9f, 1.0f, 1.2f, 1.2f, 1.2f, 1.2f });
                AddHeader(tB, "Supplier");
                AddHeader(tB, "Orders", true);
                AddHeader(tB, "Recv", true);
                AddHeader(tB, "On-Time", true);
                AddHeader(tB, "On-Time %", true);
                AddHeader(tB, "Avg Lead (d)", true);
                AddHeader(tB, "Cost Total", true);
                AddHeader(tB, "Qty Ordered", true);
                AddHeader(tB, "Qty Received", true);

                int pOrders = 0, pRecv = 0, pOnTime = 0; decimal pOnTimePctAcc = 0m, pLeadDaysAcc = 0m, pCost = 0m, pQO = 0m, pQR = 0m;
                foreach (DataRow r in dtPerf.Rows)
                {
                    AddCell(tB, SafeStr(r["SupplierName"], ""));
                    int o = SafeInt(r["Orders"]); pOrders += o; AddCellNum(tB, o);
                    int rc = SafeInt(r["Received"]); pRecv += rc; AddCellNum(tB, rc);
                    int ot = SafeInt(r["OnTime"]); pOnTime += ot; AddCellNum(tB, ot);
                    decimal otp = SafeDec(r["OnTimePct"]); pOnTimePctAcc += otp; AddCellNum(tB, otp * 100m); // show as %
                    decimal ld = (r["AvgLeadDays"] == DBNull.Value ? 0m : Convert.ToDecimal(r["AvgLeadDays"])); pLeadDaysAcc += ld; AddCellNum(tB, ld);
                    var c = SafeDec(r["TotalCost"]); pCost += c; AddCellNum(tB, c);
                    var qo = SafeDec(r["QtyOrdered"]); pQO += qo; AddCellNum(tB, qo);
                    var qr = SafeDec(r["QtyReceived"]); pQR += qr; AddCellNum(tB, qr);
                }
                var perfLbl = new PdfPCell(new Phrase("Totals (sum; On-Time % shown per-supplier above)", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f)))
                { Colspan = 1, HorizontalAlignment = Element.ALIGN_LEFT, BackgroundColor = BaseColor.LIGHT_GRAY };
                tB.AddCell(perfLbl);
                AddCellNum(tB, pOrders, true);
                AddCellNum(tB, pRecv, true);
                AddCellNum(tB, pOnTime, true);
                tB.AddCell(new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER }); // On-Time % aggregate left blank
                tB.AddCell(new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER }); // Avg Lead (d) left blank (mean of avgs could mislead)
                AddCellNum(tB, pCost, true);
                AddCellNum(tB, pQO, true);
                AddCellNum(tB, pQR, true);
                doc.Add(tB);

                doc.Add(new Paragraph("Generated at (UTC): " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm"),
                    FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, 8f))
                { SpacingBefore = 6f });

                doc.Close();

                var bytes = ms.ToArray();
                Response.Clear();
                Response.Buffer = true;
                Response.ContentType = "application/pdf";
                var disp = openInline ? "inline" : "attachment";
                Response.AddHeader("Content-Disposition", disp + "; filename=PurchaseOrders.pdf");
                Response.Cache.SetCacheability(HttpCacheability.NoCache);
                Response.BinaryWrite(bytes);
                Response.Flush();
                HttpContext.Current.ApplicationInstance.CompleteRequest();
            }
        }

        /* =========================
           ===== Shared helpers ====
           ========================= */

        private DataTable GetTable(string sql, Action<SqlCommand> addParams)
        {
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(sql, con))
                {
                    addParams(cmd);
                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);
                    return dt;
                }
            }
        }

        private static string SafeStr(object o, string defVal) { return (o == null || o == DBNull.Value) ? defVal : Convert.ToString(o); }
        private static decimal SafeDec(object o) { return (o == null || o == DBNull.Value) ? 0m : Convert.ToDecimal(o); }
        private static int SafeInt(object o) { return (o == null || o == DBNull.Value) ? 0 : Convert.ToInt32(o); }
        private static string SafeDate(object o)
        {
            if (o == null || o == DBNull.Value) return "";
            DateTime dt;
            if (DateTime.TryParse(Convert.ToString(o), out dt)) return dt.ToString("yyyy-MM-dd");
            return "";
        }

        private static void WriteCsvLine(HttpResponse response, object[] values)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < values.Length; i++)
            {
                if (i > 0) sb.Append(",");
                var s = (values[i] == null || values[i] == DBNull.Value) ? "" : Convert.ToString(values[i], CultureInfo.InvariantCulture);
                decimal m; double d; int n;
                if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out m) ||
                    double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out d) ||
                    int.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out n))
                    sb.Append(s);
                else
                    sb.Append("\"").Append(s.Replace("\"", "\"\"")).Append("\"");
            }
            sb.Append("\r\n");
            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            response.OutputStream.Write(bytes, 0, bytes.Length);
        }

        private static void AddHeader(PdfPTable tbl, string text, bool right = false)
        {
            var cell = new PdfPCell(new Phrase(text, FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f)));
            cell.BackgroundColor = new BaseColor(245, 245, 245);
            cell.HorizontalAlignment = right ? Element.ALIGN_RIGHT : Element.ALIGN_LEFT;
            tbl.AddCell(cell);
        }
        private static void AddCell(PdfPTable tbl, string text)
        {
            var cell = new PdfPCell(new Phrase(text, FontFactory.GetFont(FontFactory.HELVETICA, 9f)));
            cell.HorizontalAlignment = Element.ALIGN_LEFT;
            tbl.AddCell(cell);
        }
        private static void AddCellNum(PdfPTable tbl, decimal value, bool bold = false)
        {
            var font = bold ? FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f) : FontFactory.GetFont(FontFactory.HELVETICA, 9f);
            var cell = new PdfPCell(new Phrase(value.ToString("N2"), font)) { HorizontalAlignment = Element.ALIGN_RIGHT };
            tbl.AddCell(cell);
        }
        private static void AddCellNum(PdfPTable tbl, int value, bool bold = false)
        {
            var font = bold ? FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f) : FontFactory.GetFont(FontFactory.HELVETICA, 9f);
            var cell = new PdfPCell(new Phrase(value.ToString("N0"), font)) { HorizontalAlignment = Element.ALIGN_RIGHT };
            tbl.AddCell(cell);
        }

        private void Toast(string message)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), Guid.NewGuid().ToString(),
                "Toast(" + (message == null ? "''" : ("'" + message.Replace("'", "\\'") + "'")) + ");", true);
        }
    }
}
