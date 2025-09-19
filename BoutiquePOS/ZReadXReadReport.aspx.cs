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
    public partial class ZReadXReadReport : System.Web.UI.Page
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
                BindRegisters();
                BindCashiers();
                BindGrids();
            }
        }

        private void SetDefaultDates()
        {
            var todayUtc = DateTime.UtcNow.Date;
            txtFrom.Text = todayUtc.AddDays(-6).ToString("yyyy-MM-dd");
            txtTo.Text = todayUtc.ToString("yyyy-MM-dd");
        }

        /* ====== Filter bindings ====== */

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

        private void BindRegisters()
        {
            ddlRegister.Items.Clear();
            ddlRegister.Items.Add(new System.Web.UI.WebControls.ListItem("(Any)", ""));
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                string sql = "SELECT RegisterId, Name FROM dbo.Register";
                if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) sql += " WHERE ShopId=@ShopId";
                sql += " ORDER BY Name";
                using (var cmd = new SqlCommand(sql, con))
                {
                    if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                        cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(ddlShop.SelectedValue);
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                            ddlRegister.Items.Add(new System.Web.UI.WebControls.ListItem(Convert.ToString(rd["Name"]), Convert.ToString(rd["RegisterId"])));
                    }
                }
            }
        }

        private void BindCashiers()
        {
            ddlCashier.Items.Clear();
            ddlCashier.Items.Add(new System.Web.UI.WebControls.ListItem("(Any)", ""));
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand("SELECT UserId, FirstName FROM dbo.[User] WHERE IsBlocked=1 ORDER BY FirstName", con))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                        ddlCashier.Items.Add(new System.Web.UI.WebControls.ListItem(Convert.ToString(rd["                using (var cmd = new SqlCommand(\"SELECT UserId, FirstName FROM dbo.[User] WHERE IsBlocked=1 ORDER BY FullName\", con))\r\n"]), Convert.ToString(rd["UserId"])));
                }
            }
        }

        protected void ddlShop_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindRegisters();
        }

        /* ====== Events ====== */

        protected void btnApply_Click(object sender, EventArgs e)
        {
            gvShift.PageIndex = 0;
            gvPay.PageIndex = 0;
            BindGrids();
            Toast("Filters applied.");
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            ddlShop.SelectedIndex = 0;
            BindRegisters();
            ddlCashier.SelectedIndex = 0;
            txtSearch.Text = string.Empty;
            SetDefaultDates();
            gvShift.PageIndex = 0;
            gvPay.PageIndex = 0;
            BindGrids();
            Toast("Filters cleared.");
        }

        protected void gvShift_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvShift.PageIndex = e.NewPageIndex;
            BindShiftGrid();
        }

        protected void gvPay_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvPay.PageIndex = e.NewPageIndex;
            BindPaymentsGrid();
        }

        protected void gv_DataBound(object sender, EventArgs e)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "reinit", "initMaterialize();", true);
        }

        /* ====== Data helpers ====== */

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

        private void BindGrids()
        {
            BindShiftGrid();
            BindPaymentsGrid();
        }

        /* ===== A) Shift Summary ===== */

        private string BuildShiftSql()
        {
            var sb = new StringBuilder();
            sb.AppendLine(@"
WITH SalesWithShift AS (
    SELECT
        sh.ShiftId,
        sa.SaleId
    FROM dbo.Shift sh
    JOIN dbo.Sale  sa
      ON sa.ShopId     = sh.ShopId
     AND sa.RegisterId = sh.RegisterId
     AND sa.CreatedAtUtc >= sh.OpenedAtUtc
     AND sa.CreatedAtUtc <  COALESCE(sh.ClosedAtUtc, @ToUtcEnd)
    WHERE sh.OpenedAtUtc < @ToUtcEnd
      AND COALESCE(sh.ClosedAtUtc, @ToUtcEnd) >= @FromUtc
)
SELECT
    sh.ShiftId,
    sh.OpenedAtUtc,
    sh.ClosedAtUtc,
    s.Name AS ShopName,
    r.Name AS RegisterName,
    LTRIM(RTRIM(
        ISNULL(u.FirstName,'') +
        CASE WHEN ISNULL(u.LastName,'') = '' THEN '' ELSE ' ' + u.LastName END
    )) AS CashierName,
    COUNT(DISTINCT sa.SaleId)                   AS Receipts,
    ISNULL(SUM(sa.Total),        0)             AS NetSales,
    ISNULL(SUM(sa.TaxTotal),     0)             AS TaxTotal,
    ISNULL(SUM(sa.DiscountTotal),0)             AS DiscountTotal,
    ISNULL(SUM(CASE WHEN pm.Name = 'Cash' THEN sp.Amount ELSE 0 END), 0) AS CashAmount,
    ISNULL(SUM(CASE WHEN pm.Name <> 'Cash' THEN sp.Amount ELSE 0 END), 0) AS NonCashAmount
FROM dbo.Shift sh
JOIN dbo.Shop     s  ON s.ShopId     = sh.ShopId
JOIN dbo.Register r  ON r.RegisterId = sh.RegisterId
LEFT JOIN dbo.[User] u ON u.UserId   = sh.OpenedBy   -- opener; use sa.CashierId if you want sale cashier
LEFT JOIN SalesWithShift sws ON sws.ShiftId = sh.ShiftId
LEFT JOIN dbo.Sale        sa  ON sa.SaleId = sws.SaleId
LEFT JOIN dbo.SalePayment sp  ON sp.SaleId = sa.SaleId
LEFT JOIN dbo.PaymentMethod pm ON pm.PaymentMethodId = sp.PaymentMethodId
WHERE sh.OpenedAtUtc >= @FromUtc AND sh.OpenedAtUtc < @ToUtcEnd");
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) sb.Append(" AND sh.ShopId = @ShopId");
            if (!string.IsNullOrEmpty(ddlRegister.SelectedValue)) sb.Append(" AND sh.RegisterId = @RegisterId");
            if (!string.IsNullOrEmpty(ddlCashier.SelectedValue)) sb.Append(" AND sh.OpenedBy = @CashierId");

            sb.AppendLine(@"
GROUP BY
    sh.ShiftId, sh.OpenedAtUtc, sh.ClosedAtUtc,
    s.Name, r.Name,
    u.FirstName, u.LastName
ORDER BY sh.OpenedAtUtc DESC, sh.ShiftId DESC;");

            return sb.ToString();
        }





        private void BindShiftParams(SqlCommand cmd, DateTime fromUtc, DateTime toUtcEnd)
        {
            cmd.Parameters.Add("@FromUtc", SqlDbType.DateTime2).Value = fromUtc;
            cmd.Parameters.Add("@ToUtcEnd", SqlDbType.DateTime2).Value = toUtcEnd;
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(ddlShop.SelectedValue);
            if (!string.IsNullOrEmpty(ddlRegister.SelectedValue))
                cmd.Parameters.Add("@RegisterId", SqlDbType.Int).Value = Convert.ToInt32(ddlRegister.SelectedValue);
            if (!string.IsNullOrEmpty(ddlCashier.SelectedValue))
                cmd.Parameters.Add("@CashierId", SqlDbType.Int).Value = Convert.ToInt32(ddlCashier.SelectedValue);
        }

        private void BindShiftGrid()
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd)) Toast("Invalid dates; using defaults.");
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildShiftSql(), con))
                {
                    BindShiftParams(cmd, fromUtc, toUtcEnd);
                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);

                    // search: ShiftId / Register / Cashier
                    var view = dt.DefaultView;
                    var q = (txtSearch.Text ?? string.Empty).Trim();
                    if (q.Length > 0)
                    {
                        q = q.Replace("'", "''");
                        view.RowFilter = string.Format("Convert(ShiftId, 'System.String') LIKE '%{0}%' OR RegisterName LIKE '%{0}%' OR CashierName LIKE '%{0}%'", q);
                    }

                    gvShift.DataSource = view;
                    gvShift.DataBind();
                }
            }
        }

        /* ===== B) Payments by Method ===== */

        private string BuildPaymentsSql()
        {
            var sb = new StringBuilder();
            sb.AppendLine(@"
SELECT
    sh.Name AS ShopName,
    r.Name  AS RegisterName,
    MAX(LTRIM(RTRIM(
        ISNULL(u.FirstName,'') +
        CASE WHEN ISNULL(u.LastName,'') = '' THEN '' ELSE ' ' + u.LastName END
    ))) AS CashierName,
    pm.Name AS PaymentMethod,
    SUM(sp.Amount) AS Amount
FROM dbo.SalePayment sp
JOIN dbo.Sale sa            ON sa.SaleId = sp.SaleId
LEFT JOIN dbo.Shop sh       ON sh.ShopId = sa.ShopId
LEFT JOIN dbo.Register r    ON r.RegisterId = sa.RegisterId
LEFT JOIN dbo.[User] u      ON u.UserId = sa.CashierId
LEFT JOIN dbo.PaymentMethod pm ON pm.PaymentMethodId = sp.PaymentMethodId
WHERE sa.CreatedAtUtc >= @FromUtc AND sa.CreatedAtUtc < @ToUtcEnd");
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) sb.Append(" AND sa.ShopId = @ShopId");
            if (!string.IsNullOrEmpty(ddlRegister.SelectedValue)) sb.Append(" AND sa.RegisterId = @RegisterId");
            if (!string.IsNullOrEmpty(ddlCashier.SelectedValue)) sb.Append(" AND sa.CashierId = @CashierId");

            sb.AppendLine(@"
GROUP BY sh.Name, r.Name, pm.Name
ORDER BY sh.Name, r.Name, pm.Name;");

            return sb.ToString();
        }


        private void BindPaymentsParams(SqlCommand cmd, DateTime fromUtc, DateTime toUtcEnd)
        {
            cmd.Parameters.Add("@FromUtc", SqlDbType.DateTime2).Value = fromUtc;
            cmd.Parameters.Add("@ToUtcEnd", SqlDbType.DateTime2).Value = toUtcEnd;
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(ddlShop.SelectedValue);
            if (!string.IsNullOrEmpty(ddlRegister.SelectedValue))
                cmd.Parameters.Add("@RegisterId", SqlDbType.Int).Value = Convert.ToInt32(ddlRegister.SelectedValue);
            if (!string.IsNullOrEmpty(ddlCashier.SelectedValue))
                cmd.Parameters.Add("@CashierId", SqlDbType.Int).Value = Convert.ToInt32(ddlCashier.SelectedValue);
        }

        private void BindPaymentsGrid()
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd)) Toast("Invalid dates; using defaults.");
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildPaymentsSql(), con))
                {
                    BindPaymentsParams(cmd, fromUtc, toUtcEnd);
                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);
                    gvPay.DataSource = dt;
                    gvPay.DataBind();
                }
            }
        }

        /* ====== Exports ====== */

        protected void btnCsv_Click(object sender, EventArgs e)
        {
            DateTime fromUtc, toUtcEnd;
            TryGetDateRangeUtc(out fromUtc, out toUtcEnd);

            var dtA = GetTable(BuildShiftSql(), cmd => BindShiftParams(cmd, fromUtc, toUtcEnd));
            var dtB = GetTable(BuildPaymentsSql(), cmd => BindPaymentsParams(cmd, fromUtc, toUtcEnd));

            Response.Clear();
            Response.Buffer = true;
            Response.ContentType = "text/csv";
            Response.AddHeader("Content-Disposition", "attachment; filename=ZReadXRead.csv");
            Response.Cache.SetCacheability(HttpCacheability.NoCache);

            // UTF-8 BOM
            Response.OutputStream.WriteByte(0xEF);
            Response.OutputStream.WriteByte(0xBB);
            Response.OutputStream.WriteByte(0xBF);

            // Section A
            WriteCsvLine(Response, new object[] { "Shift Summary" });
            WriteCsvLine(Response, new object[] { "Shift Id", "Opened (UTC)", "Closed (UTC)", "Shop", "Register", "Cashier", "Receipts", "Net Sales", "Tax", "Discounts", "Cash", "Non-Cash", "Over/Short" });
            foreach (DataRow r in dtA.Rows)
                WriteCsvLine(Response, new object[] {
                    r["ShiftId"], r["OpenedAtUtc"], r["ClosedAtUtc"], r["ShopName"], r["RegisterName"], r["CashierName"],
                    r["Receipts"], r["NetSales"], r["TaxTotal"], r["DiscountTotal"], r["CashAmount"], r["NonCashAmount"]
                });
            Response.OutputStream.Write(Encoding.UTF8.GetBytes("\r\n"), 0, 2);

            // Section B
            WriteCsvLine(Response, new object[] { "Payments by Method" });
            WriteCsvLine(Response, new object[] { "Shift Id", "Shop", "Register", "Cashier", "Payment Method", "Amount" });
            foreach (DataRow r in dtB.Rows)
                WriteCsvLine(Response, new object[] {
                    r["ShiftId"], r["ShopName"], r["RegisterName"], r["CashierName"], r["PaymentMethod"], r["Amount"]
                });

            Response.Flush();
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }

        protected void btnPdf_Click(object sender, EventArgs e) { ExportPdf(false); }
        protected void btnPrint_Click(object sender, EventArgs e) { ExportPdf(true); }

        private void ExportPdf(bool openInline)
        {
            DateTime fromUtc, toUtcEnd;
            TryGetDateRangeUtc(out fromUtc, out toUtcEnd);

            var dtA = GetTable(BuildShiftSql(), cmd => BindShiftParams(cmd, fromUtc, toUtcEnd));
            var dtB = GetTable(BuildPaymentsSql(), cmd => BindPaymentsParams(cmd, fromUtc, toUtcEnd));

            // Branding (ReceiptTemplate)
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
                var doc = new Document(PageSize.A4.Rotate(), 36f, 36f, 48f, 36f);
                PdfWriter.GetInstance(doc, ms);
                doc.Open();

                // Header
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

                doc.Add(new Paragraph("Z-Read / X-Read (per Shift/Register)", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12f)) { SpacingBefore = 8f, SpacingAfter = 2f });

                // Filter summary
                var fsb = new StringBuilder();
                fsb.Append("Date (UTC): ").Append(txtFrom.Text).Append(" to ").Append(txtTo.Text);
                if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) fsb.Append(" | Shop: ").Append(ddlShop.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlRegister.SelectedValue)) fsb.Append(" | Register: ").Append(ddlRegister.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlCashier.SelectedValue)) fsb.Append(" | Cashier: ").Append(ddlCashier.SelectedItem.Text);
                doc.Add(new Paragraph(fsb.ToString(), FontFactory.GetFont(FontFactory.HELVETICA, 9f)) { SpacingAfter = 6f });

                /* Section A */
                doc.Add(new Paragraph("A) Shift Summary", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10f)) { SpacingAfter = 4f });
                var tA = new PdfPTable(13) { WidthPercentage = 100f };
                tA.SetWidths(new float[] { 1.0f, 1.2f, 1.2f, 1.2f, 1.2f, 1.5f, .9f, 1.1f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f });
                AddHeader(tA, "Shift Id");
                AddHeader(tA, "Opened");
                AddHeader(tA, "Closed");
                AddHeader(tA, "Shop");
                AddHeader(tA, "Register");
                AddHeader(tA, "Cashier");
                AddHeader(tA, "Receipts", true);
                AddHeader(tA, "Net Sales", true);
                AddHeader(tA, "Tax", true);
                AddHeader(tA, "Discounts", true);
                AddHeader(tA, "Cash", true);
                AddHeader(tA, "Non-Cash", true);
                AddHeader(tA, "Over/Short", true);

                int tRc = 0; decimal tNet = 0m, tTax = 0m, tDisc = 0m, tCash = 0m, tNon = 0m, tOS = 0m;
                foreach (DataRow r in dtA.Rows)
                {
                    AddCell(tA, Convert.ToString(r["ShiftId"]));
                    AddCell(tA, SafeDateTime(r["OpenedAtUtc"]));
                    AddCell(tA, SafeDateTime(r["ClosedAtUtc"]));
                    AddCell(tA, SafeStr(r["ShopName"], ""));
                    AddCell(tA, SafeStr(r["RegisterName"], ""));
                    AddCell(tA, SafeStr(r["CashierName"], ""));
                    int rc = SafeInt(r["Receipts"]); tRc += rc; AddCellNum(tA, rc);
                    var net = SafeDec(r["NetSales"]); tNet += net; AddCellNum(tA, net);
                    var tax = SafeDec(r["TaxTotal"]); tTax += tax; AddCellNum(tA, tax);
                    var ds = SafeDec(r["DiscountTotal"]); tDisc += ds; AddCellNum(tA, ds);
                    var ca = SafeDec(r["CashAmount"]); tCash += ca; AddCellNum(tA, ca);
                    var nc = SafeDec(r["NonCashAmount"]); tNon += nc; AddCellNum(tA, nc);
                   
                }
                var totLbl = new PdfPCell(new Phrase("Totals", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f)))
                { Colspan = 6, HorizontalAlignment = Element.ALIGN_RIGHT, BackgroundColor = BaseColor.LIGHT_GRAY };
                tA.AddCell(totLbl); AddCellNum(tA, tRc, true); AddCellNum(tA, tNet, true); AddCellNum(tA, tTax, true); AddCellNum(tA, tDisc, true); AddCellNum(tA, tCash, true); AddCellNum(tA, tNon, true); AddCellNum(tA, tOS, true);
                doc.Add(tA);

                /* Section B */
                doc.Add(new Paragraph("B) Payments by Method", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10f)) { SpacingBefore = 10f, SpacingAfter = 4f });
                var tB = new PdfPTable(6) { WidthPercentage = 100f };
                tB.SetWidths(new float[] { 1.0f, 1.2f, 1.2f, 1.4f, 1.4f, 1.0f });
                AddHeader(tB, "Shift Id");
                AddHeader(tB, "Shop");
                AddHeader(tB, "Register");
                AddHeader(tB, "Cashier");
                AddHeader(tB, "Payment Method");
                AddHeader(tB, "Amount", true);

                decimal tBsum = 0m;
                foreach (DataRow r in dtB.Rows)
                {
                    AddCell(tB, Convert.ToString(r["ShiftId"]));
                    AddCell(tB, SafeStr(r["ShopName"], ""));
                    AddCell(tB, SafeStr(r["RegisterName"], ""));
                    AddCell(tB, SafeStr(r["CashierName"], ""));
                    AddCell(tB, SafeStr(r["PaymentMethod"], ""));
                    var amt = SafeDec(r["Amount"]); tBsum += amt; AddCellNum(tB, amt);
                }
                var totB = new PdfPCell(new Phrase("Total Payments", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f)))
                { Colspan = 5, HorizontalAlignment = Element.ALIGN_RIGHT, BackgroundColor = BaseColor.LIGHT_GRAY };
                tB.AddCell(totB); AddCellNum(tB, tBsum, true);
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
                Response.AddHeader("Content-Disposition", disp + "; filename=ZReadXRead.pdf");
                Response.Cache.SetCacheability(HttpCacheability.NoCache);
                Response.BinaryWrite(bytes);
                Response.Flush();
                HttpContext.Current.ApplicationInstance.CompleteRequest();
            }
        }

        /* ===== Shared helpers ===== */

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
        private static string SafeDateTime(object o)
        {
            if (o == null || o == DBNull.Value) return "";
            DateTime dt; if (DateTime.TryParse(Convert.ToString(o), out dt)) return dt.ToString("yyyy-MM-dd HH:mm");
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
