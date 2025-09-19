using BoutiquePOS.Data;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Image = iTextSharp.text.Image;

namespace BoutiquePOS.Web.Reports
{
    public partial class PaymentsBreakdownReport : System.Web.UI.Page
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
                BindPaymentMethods();
                BindGrids();
            }
        }

        private void SetDefaultDates()
        {
            var todayUtc = DateTime.UtcNow.Date;
            txtFrom.Text = todayUtc.AddDays(-6).ToString("yyyy-MM-dd");
            txtTo.Text = todayUtc.ToString("yyyy-MM-dd");
        }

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
                string sql = "SELECT RegisterId, Name FROM dbo.Register WHERE IsActive=1";
                if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) sql += " AND ShopId=@ShopId";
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
                using (var cmd = new SqlCommand("SELECT UserId,(FirstName+' '+LastName) AS FullName FROM dbo.[User] WHERE IsBlocked=0 ORDER BY FirstName, LastName", con))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                        ddlCashier.Items.Add(new System.Web.UI.WebControls.ListItem(Convert.ToString(rd["FullName"]), Convert.ToString(rd["UserId"])));
                }
            }
        }

        private void BindPaymentMethods()
        {
            ddlPaymentMethod.Items.Clear();
            ddlPaymentMethod.Items.Add(new System.Web.UI.WebControls.ListItem("(Any)", ""));
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand("SELECT PaymentMethodId, Name FROM dbo.PaymentMethod WHERE IsActive=1 ORDER BY Name", con))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                        ddlPaymentMethod.Items.Add(new System.Web.UI.WebControls.ListItem(Convert.ToString(rd["Name"]), Convert.ToString(rd["PaymentMethodId"])));
                }
            }
        }

        protected void ddlShop_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindRegisters();
        }

        protected void btnApply_Click(object sender, EventArgs e)
        {
            gvMethods.PageIndex = 0;
            gvShifts.PageIndex = 0;
            BindGrids();
            Toast("Filters applied.");
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            ddlShop.SelectedIndex = 0;
            BindRegisters();
            ddlCashier.SelectedIndex = 0;
            ddlPaymentMethod.SelectedIndex = 0;
            SetDefaultDates();
            gvMethods.PageIndex = 0;
            gvShifts.PageIndex = 0;
            BindGrids();
            Toast("Filters cleared.");
        }

        protected void gvMethods_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvMethods.PageIndex = e.NewPageIndex;
            BindPaymentsGrid();
        }

        protected void gvShifts_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvShifts.PageIndex = e.NewPageIndex;
            BindShiftsGrid();
        }

        protected void gv_DataBound(object sender, EventArgs e)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "reinit", "initMaterialize();", true);
        }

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
            BindPaymentsGrid();
            BindShiftsGrid();
        }

        /* ===========================
           == A) Payments by Method ==
           =========================== */
        private string BuildPaymentsSql()
        {
            var sb = new StringBuilder();
            sb.AppendLine(@"
SELECT 
    pm.Name AS PaymentMethodName,
    CASE WHEN pm.IsCash=1 THEN 'Yes' ELSE 'No' END AS IsCash,
    COUNT(*) AS TxnCount,
    SUM(sp.Amount) AS AmountTotal
FROM dbo.SalePayment sp
JOIN dbo.PaymentMethod pm ON pm.PaymentMethodId = sp.PaymentMethodId
JOIN dbo.Sale s          ON s.SaleId = sp.SaleId
WHERE s.CreatedAtUtc >= @FromUtc AND s.CreatedAtUtc < @ToUtcEnd
  AND s.Status='COMPLETED'");
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) sb.Append(" AND s.ShopId=@ShopId");
            if (!string.IsNullOrEmpty(ddlRegister.SelectedValue)) sb.Append(" AND s.RegisterId=@RegisterId");
            if (!string.IsNullOrEmpty(ddlCashier.SelectedValue)) sb.Append(" AND s.CashierId=@CashierId");
            if (!string.IsNullOrEmpty(ddlPaymentMethod.SelectedValue)) sb.Append(" AND sp.PaymentMethodId=@PaymentMethodId");
            sb.AppendLine(@"
GROUP BY pm.Name, pm.IsCash
ORDER BY pm.IsCash DESC, pm.Name");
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
            if (!string.IsNullOrEmpty(ddlPaymentMethod.SelectedValue))
                cmd.Parameters.Add("@PaymentMethodId", SqlDbType.Int).Value = Convert.ToInt32(ddlPaymentMethod.SelectedValue);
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
                    DataTable dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);
                    gvMethods.DataSource = dt;
                    gvMethods.DataBind();
                }
            }
        }

        /* ===========================
           == B) Shift Over / Short ==
           =========================== */
        private string BuildShiftsSql()
        {
            // NetCash is SUM(CashTxn.Amount). Over/Short = ClosingCash - (OpeningFloat + NetCash)
            var sb = new StringBuilder();
            sb.AppendLine(@"
WITH cte AS (
  SELECT ShiftId, SUM(Amount) AS NetCash
  FROM dbo.CashTxn
  GROUP BY ShiftId
)
SELECT 
  sh.ShiftId,
  sh.OpenedAtUtc, sh.ClosedAtUtc,
  sh.OpeningFloat, sh.ClosingCash,
  ISNULL(cte.NetCash,0) AS NetCash,
  (sh.OpeningFloat + ISNULL(cte.NetCash,0)) AS ExpectedCash,
  (sh.ClosingCash - (sh.OpeningFloat + ISNULL(cte.NetCash,0))) AS OverShort,
  rg.Name AS RegisterName,
  sp.Name AS ShopName
FROM dbo.Shift sh
JOIN dbo.Register rg ON rg.RegisterId = sh.RegisterId
JOIN dbo.Shop sp     ON sp.ShopId = sh.ShopId
LEFT JOIN cte        ON cte.ShiftId = sh.ShiftId
WHERE sh.Status='CLOSED' AND sh.ClosedAtUtc >= @FromUtc AND sh.ClosedAtUtc < @ToUtcEnd");
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) sb.Append(" AND sh.ShopId=@ShopId");
            if (!string.IsNullOrEmpty(ddlRegister.SelectedValue)) sb.Append(" AND sh.RegisterId=@RegisterId");
            sb.AppendLine("ORDER BY sh.ClosedAtUtc DESC");
            return sb.ToString();
        }

        private void BindShiftsParams(SqlCommand cmd, DateTime fromUtc, DateTime toUtcEnd)
        {
            cmd.Parameters.Add("@FromUtc", SqlDbType.DateTime2).Value = fromUtc;
            cmd.Parameters.Add("@ToUtcEnd", SqlDbType.DateTime2).Value = toUtcEnd;
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(ddlShop.SelectedValue);
            if (!string.IsNullOrEmpty(ddlRegister.SelectedValue))
                cmd.Parameters.Add("@RegisterId", SqlDbType.Int).Value = Convert.ToInt32(ddlRegister.SelectedValue);
        }

        private void BindShiftsGrid()
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd)) Toast("Invalid dates; using defaults.");
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildShiftsSql(), con))
                {
                    BindShiftsParams(cmd, fromUtc, toUtcEnd);
                    DataTable dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);
                    gvShifts.DataSource = dt;
                    gvShifts.DataBind();
                }
            }
        }

        /* =========================
           ======= Exports =========
           ========================= */

        protected void btnCsv_Click(object sender, EventArgs e)
        {
            // Build both datasets then stream a single CSV with two sections
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd)) { Toast("Invalid date range."); return; }

            DataTable dtA = GetTable(BuildPaymentsSql(), (cmd) => BindPaymentsParams(cmd, fromUtc, toUtcEnd));
            DataTable dtB = GetTable(BuildShiftsSql(), (cmd) => BindShiftsParams(cmd, fromUtc, toUtcEnd));

            Response.Clear();
            Response.Buffer = true;
            Response.ContentType = "text/csv";
            Response.AddHeader("Content-Disposition", "attachment; filename=PaymentsBreakdown.csv");
            Response.Cache.SetCacheability(HttpCacheability.NoCache);

            // UTF-8 BOM
            Response.OutputStream.WriteByte(0xEF);
            Response.OutputStream.WriteByte(0xBB);
            Response.OutputStream.WriteByte(0xBF);

            // Section A
            WriteCsvLine(Response, new object[] { "Payments by Method" });
            WriteCsvLine(Response, new object[] { "Payment Method", "Cash?", "Payments", "Amount" });
            foreach (DataRow r in dtA.Rows)
                WriteCsvLine(Response, new object[] { r["PaymentMethodName"], r["IsCash"], r["TxnCount"], r["AmountTotal"] });
            Response.OutputStream.Write(Encoding.UTF8.GetBytes("\r\n"), 0, 2);

            // Section B
            WriteCsvLine(Response, new object[] { "Shift Over/Short" });
            WriteCsvLine(Response, new object[] { "Shop", "Register", "Shift #", "Opened (UTC)", "Closed (UTC)", "Opening Float", "Net Cash Txns", "Expected Cash", "Closing Cash", "Over/(Short)" });
            foreach (DataRow r in dtB.Rows)
                WriteCsvLine(Response, new object[] {
                    r["ShopName"], r["RegisterName"], r["ShiftId"], r["OpenedAtUtc"], r["ClosedAtUtc"],
                    r["OpeningFloat"], r["NetCash"], r["ExpectedCash"], r["ClosingCash"], r["OverShort"]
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

            DataTable dtA = GetTable(BuildPaymentsSql(), (cmd) => BindPaymentsParams(cmd, fromUtc, toUtcEnd));
            DataTable dtB = GetTable(BuildShiftsSql(), (cmd) => BindShiftsParams(cmd, fromUtc, toUtcEnd));

            // Branding from ReceiptTemplate (or defaults)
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
                var doc = new Document(PageSize.A4, 36f, 36f, 48f, 36f);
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

                doc.Add(new Paragraph("Payments Breakdown", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12f)) { SpacingBefore = 8f, SpacingAfter = 2f });

                // Filters summary
                var fsb = new StringBuilder();
                fsb.Append("Date (UTC): ").Append(txtFrom.Text).Append(" to ").Append(txtTo.Text);
                if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) fsb.Append(" | Shop: ").Append(ddlShop.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlRegister.SelectedValue)) fsb.Append(" | Register: ").Append(ddlRegister.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlCashier.SelectedValue)) fsb.Append(" | Cashier: ").Append(ddlCashier.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlPaymentMethod.SelectedValue)) fsb.Append(" | Method: ").Append(ddlPaymentMethod.SelectedItem.Text);
                doc.Add(new Paragraph(fsb.ToString(), FontFactory.GetFont(FontFactory.HELVETICA, 9f)) { SpacingAfter = 6f });

                // Section A table
                doc.Add(new Paragraph("A) Payments by Method", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10f)) { SpacingAfter = 4f });
                var tA = new PdfPTable(4) { WidthPercentage = 100f };
                tA.SetWidths(new float[] { 2.2f, .8f, .9f, 1.1f });
                AddHeader(tA, "Payment Method");
                AddHeader(tA, "Cash?", true);
                AddHeader(tA, "Payments", true);
                AddHeader(tA, "Amount", true);

                decimal aTotal = 0m; int aCount = 0;
                foreach (DataRow r in dtA.Rows)
                {
                    AddCell(tA, SafeStr(r["PaymentMethodName"], ""));
                    AddCell(tA, SafeStr(r["IsCash"], ""));
                    int n = (r["TxnCount"] == DBNull.Value ? 0 : Convert.ToInt32(r["TxnCount"])); aCount += n; AddCellNum(tA, n);
                    var amt = SafeDec(r["AmountTotal"]); aTotal += amt; AddCellNum(tA, amt);
                }
                var lbl = new PdfPCell(new Phrase("Totals", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f))) { BackgroundColor = BaseColor.LIGHT_GRAY, Colspan = 2, HorizontalAlignment = Element.ALIGN_RIGHT };
                tA.AddCell(lbl); AddCellNum(tA, aCount, true); AddCellNum(tA, aTotal, true);
                doc.Add(tA);

                // Section B table
                doc.Add(new Paragraph("B) Shift Over/Short", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10f)) { SpacingBefore = 10f, SpacingAfter = 4f });
                var tB = new PdfPTable(10) { WidthPercentage = 100f };
                tB.SetWidths(new float[] { 1.2f, 1.2f, .8f, 1.3f, 1.3f, 1.1f, 1.2f, 1.2f, 1.1f, 1.2f });
                AddHeader(tB, "Shop");
                AddHeader(tB, "Register");
                AddHeader(tB, "Shift #", true);
                AddHeader(tB, "Opened (UTC)");
                AddHeader(tB, "Closed (UTC)");
                AddHeader(tB, "Opening Float", true);
                AddHeader(tB, "Net Cash Txns", true);
                AddHeader(tB, "Expected Cash", true);
                AddHeader(tB, "Closing Cash", true);
                AddHeader(tB, "Over/(Short)", true);

                decimal sumOpen = 0m, sumNet = 0m, sumExp = 0m, sumClose = 0m, sumDiff = 0m;
                foreach (DataRow r in dtB.Rows)
                {
                    AddCell(tB, SafeStr(r["ShopName"], ""));
                    AddCell(tB, SafeStr(r["RegisterName"], ""));
                    AddCellNum(tB, (r["ShiftId"] == DBNull.Value ? 0 : Convert.ToInt32(r["ShiftId"])));
                    AddCell(tB, Convert.ToDateTime(r["OpenedAtUtc"]).ToString("yyyy-MM-dd HH:mm"));
                    AddCell(tB, Convert.ToDateTime(r["ClosedAtUtc"]).ToString("yyyy-MM-dd HH:mm"));
                    var of = SafeDec(r["OpeningFloat"]); sumOpen += of; AddCellNum(tB, of);
                    var nc = SafeDec(r["NetCash"]); sumNet += nc; AddCellNum(tB, nc);
                    var ex = SafeDec(r["ExpectedCash"]); sumExp += ex; AddCellNum(tB, ex);
                    var cc = SafeDec(r["ClosingCash"]); sumClose += cc; AddCellNum(tB, cc);
                    var os = SafeDec(r["OverShort"]); sumDiff += os; AddCellNum(tB, os);
                }

                var tot = new PdfPCell(new Phrase("Totals", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f))) { Colspan = 5, HorizontalAlignment = Element.ALIGN_RIGHT, BackgroundColor = BaseColor.LIGHT_GRAY };
                tB.AddCell(tot);
                AddCellNum(tB, sumOpen, true);
                AddCellNum(tB, sumNet, true);
                AddCellNum(tB, sumExp, true);
                AddCellNum(tB, sumClose, true);
                AddCellNum(tB, sumDiff, true);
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
                Response.AddHeader("Content-Disposition", disp + "; filename=PaymentsBreakdown.pdf");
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

        private static void WriteCsvLine(HttpResponse response, object[] values)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < values.Length; i++)
            {
                if (i > 0) sb.Append(",");
                var s = (values[i] == null || values[i] == DBNull.Value) ? "" : Convert.ToString(values[i], CultureInfo.InvariantCulture);
                decimal m; double d;
                if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out m) ||
                    double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out d))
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
