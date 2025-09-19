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
    public partial class GiftCardsReport : System.Web.UI.Page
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
                BindGiftCards();
                BindStatuses();
                // Columns are declared in .aspx; if you prefer code-defined columns, uncomment EnsureTxnGridColumns()
                // EnsureTxnGridColumns();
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

        private void BindGiftCards()
        {
            ddlGiftCard.Items.Clear();
            ddlGiftCard.Items.Add(new System.Web.UI.WebControls.ListItem("(Any)", ""));
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand("SELECT GiftCardId, Code FROM dbo.GiftCard ORDER BY Code", con))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        ddlGiftCard.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(rd["Code"]), Convert.ToString(rd["GiftCardId"])));
                    }
                }
            }
        }

        private void BindStatuses()
        {
            ddlStatus.Items.Clear();
            ddlStatus.Items.Add(new System.Web.UI.WebControls.ListItem("(Any)", ""));
            ddlStatus.Items.Add(new System.Web.UI.WebControls.ListItem("Active", "ACTIVE"));
            ddlStatus.Items.Add(new System.Web.UI.WebControls.ListItem("Expired", "EXPIRED"));
        }

        /* ============================
           ======= Grid binding =======
           ============================ */

        protected void btnApply_Click(object sender, EventArgs e)
        {
            gvCards.PageIndex = 0;
            gvTxns.PageIndex = 0;
            BindGrids();
            Toast("Filters applied.");
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            ddlGiftCard.SelectedIndex = 0;
            ddlStatus.SelectedIndex = 0;
            txtSearch.Text = string.Empty;
            SetDefaultDates();
            gvCards.PageIndex = 0;
            gvTxns.PageIndex = 0;
            BindGrids();
            Toast("Filters cleared.");
        }

        protected void gvCards_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvCards.PageIndex = e.NewPageIndex;
            BindDirectoryGrid();
        }

        protected void gvTxns_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvTxns.PageIndex = e.NewPageIndex;
            BindTransactionsGrid();
        }

        protected void gv_DataBound(object sender, EventArgs e)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "reinit", "initMaterialize();", true);
        }

        protected void gvCards_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;
            var statusText = Convert.ToString(DataBinder.Eval(e.Row.DataItem, "StatusText"));
            var cell = e.Row.Cells[5];
            if (statusText == "Active")
                cell.Text = "<span class='chip-status active-chip'>Active</span>";
            else if (statusText == "Expired")
                cell.Text = "<span class='chip-status expired-chip'>Expired</span>";
        }

        private void BindGrids()
        {
            BindDirectoryGrid();
            BindTransactionsGrid();
        }

        /* ===== A) Directory ===== */

        private string BuildDirectorySql()
        {
            var sb = new StringBuilder();
            sb.AppendLine(@"
SELECT
    gc.GiftCardId,
    gc.Code,
    gc.IssuedAtUtc,
    ISNULL(gc.InitialAmount,0) AS InitialAmount,
    ISNULL(gc.Balance,0) AS Balance,
    gc.ExpiresAtUtc,
    CASE
        WHEN gc.ExpiresAtUtc IS NOT NULL AND gc.ExpiresAtUtc < CAST(SYSUTCDATETIME() AS DATE) THEN 'Expired'
        ELSE 'Active'
    END AS StatusText
FROM dbo.GiftCard gc
WHERE 1=1");
            if (!string.IsNullOrEmpty(ddlGiftCard.SelectedValue))
                sb.Append(" AND gc.GiftCardId=@GiftCardId");
            if (ddlStatus.SelectedValue == "ACTIVE")
                sb.Append(" AND (gc.ExpiresAtUtc IS NULL OR gc.ExpiresAtUtc >= CAST(SYSUTCDATETIME() AS DATE))");
            else if (ddlStatus.SelectedValue == "EXPIRED")
                sb.Append(" AND (gc.ExpiresAtUtc IS NOT NULL AND gc.ExpiresAtUtc < CAST(SYSUTCDATETIME() AS DATE))");
            sb.AppendLine(" ORDER BY gc.Code");
            return sb.ToString();
        }

        private void BindDirectoryParams(SqlCommand cmd)
        {
            if (!string.IsNullOrEmpty(ddlGiftCard.SelectedValue))
                cmd.Parameters.Add("@GiftCardId", SqlDbType.Int).Value = Convert.ToInt32(ddlGiftCard.SelectedValue);
        }

        private void BindDirectoryGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildDirectorySql(), con))
                {
                    BindDirectoryParams(cmd);
                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);

                    // search by Code
                    var view = dt.DefaultView;
                    var q = (txtSearch.Text ?? string.Empty).Trim();
                    if (q.Length > 0)
                    {
                        q = q.Replace("'", "''");
                        view.RowFilter = string.Format("Code LIKE '%{0}%'", q);
                    }

                    gvCards.DataSource = view;
                    gvCards.DataBind();
                }
            }
        }

        /* ===== B) Transactions ===== */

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

        private string BuildTransactionsSql()
        {
            var sb = new StringBuilder();
            sb.AppendLine(@"
SELECT
    tx.GiftCardTxnId,
    tx.CreatedAtUtc       AS CreatedAtUtc,
    tx.CreatedAtUtc       AS IssuedAtUtc,   -- keep both to satisfy any pre-existing bindings/exports
    gc.Code,
    CASE WHEN tx.AmountDelta < 0 THEN 'REDEEM' ELSE 'LOAD' END AS TxnType,
    ABS(tx.AmountDelta)   AS Amount,
    COALESCE(NULLIF(tx.Reason,''), CONCAT(tx.RefTable, ':', CAST(tx.RefId AS varchar(32)))) AS [Reference]
FROM dbo.GiftCardTxn AS tx
INNER JOIN dbo.GiftCard AS gc ON gc.GiftCardId = tx.GiftCardId
WHERE tx.CreatedAtUtc >= @FromUtc AND tx.CreatedAtUtc < @ToUtcEnd");

            if (!string.IsNullOrWhiteSpace(ddlGiftCard.SelectedValue))
                sb.AppendLine("  AND tx.GiftCardId = @GiftCardId");

            sb.AppendLine("ORDER BY tx.CreatedAtUtc DESC, tx.GiftCardTxnId DESC;");
            return sb.ToString();
        }

        private void BindTransactionsParams(SqlCommand cmd, DateTime fromUtc, DateTime toUtcEnd)
        {
            cmd.Parameters.Add("@FromUtc", SqlDbType.DateTime2).Value = fromUtc;
            cmd.Parameters.Add("@ToUtcEnd", SqlDbType.DateTime2).Value = toUtcEnd;
            if (!string.IsNullOrEmpty(ddlGiftCard.SelectedValue))
                cmd.Parameters.Add("@GiftCardId", SqlDbType.Int).Value = Convert.ToInt32(ddlGiftCard.SelectedValue);
        }

        private void BindTransactionsGrid()
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd)) Toast("Invalid dates; using defaults.");

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildTransactionsSql(), con))
                {
                    BindTransactionsParams(cmd, fromUtc, toUtcEnd);
                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);

                    // Safety: ensure both names are present
                    if (!dt.Columns.Contains("CreatedAtUtc") && dt.Columns.Contains("IssuedAtUtc"))
                    {
                        dt.Columns.Add("CreatedAtUtc", typeof(DateTime));
                        foreach (DataRow r in dt.Rows) r["CreatedAtUtc"] = r["IssuedAtUtc"];
                    }
                    if (!dt.Columns.Contains("IssuedAtUtc") && dt.Columns.Contains("CreatedAtUtc"))
                    {
                        dt.Columns.Add("IssuedAtUtc", typeof(DateTime));
                        foreach (DataRow r in dt.Rows) r["IssuedAtUtc"] = r["CreatedAtUtc"];
                    }

                    gvTxns.DataSource = dt;
                    gvTxns.DataBind();
                }
            }
        }

        /* =========================
           ========= Export ========
           ========================= */

        protected void btnCsv_Click(object sender, EventArgs e)
        {
            DateTime fromUtc, toUtcEnd;
            TryGetDateRangeUtc(out fromUtc, out toUtcEnd);

            var dtA = GetTable(BuildDirectorySql(), BindDirectoryParams);
            var dtB = GetTable(BuildTransactionsSql(), cmd => BindTransactionsParams(cmd, fromUtc, toUtcEnd));

            Response.Clear();
            Response.Buffer = true;
            Response.ContentType = "text/csv";
            Response.AddHeader("Content-Disposition", "attachment; filename=GiftCards.csv");
            Response.Cache.SetCacheability(HttpCacheability.NoCache);

            // UTF-8 BOM
            Response.OutputStream.WriteByte(0xEF);
            Response.OutputStream.WriteByte(0xBB);
            Response.OutputStream.WriteByte(0xBF);

            // Section A
            WriteCsvLine(Response, new object[] { "Gift Cards Directory" });
            WriteCsvLine(Response, new object[] { "Code", "Created (UTC)", "Initial Value", "Balance", "Expiry (UTC)", "Status" });
            foreach (DataRow r in dtA.Rows)
                WriteCsvLine(Response, new object[] {
                    r["Code"], r["IssuedAtUtc"], r["InitialAmount"], r["Balance"], r["ExpiresAtUtc"], r["StatusText"]
                });
            Response.OutputStream.Write(Encoding.UTF8.GetBytes("\r\n"), 0, 2);

            // Section B
            WriteCsvLine(Response, new object[] { "Transactions" });
            WriteCsvLine(Response, new object[] { "When (UTC)", "Gift Card", "Type", "Amount", "Ref/Note" });
            foreach (DataRow r in dtB.Rows)
                WriteCsvLine(Response, new object[] {
                    r["CreatedAtUtc"], r["Code"], r["TxnType"], r["Amount"], r["Reference"]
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

            var dtA = GetTable(BuildDirectorySql(), BindDirectoryParams);
            var dtB = GetTable(BuildTransactionsSql(), cmd => BindTransactionsParams(cmd, fromUtc, toUtcEnd));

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

                // Title + filters
                doc.Add(new Paragraph("Gift Cards", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12f)) { SpacingBefore = 8f, SpacingAfter = 2f });
                var fsb = new StringBuilder();
                fsb.Append("Txn Date (UTC): ").Append(txtFrom.Text).Append(" to ").Append(txtTo.Text);
                if (!string.IsNullOrEmpty(ddlGiftCard.SelectedValue)) fsb.Append(" | Gift Card: ").Append(ddlGiftCard.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlStatus.SelectedValue)) fsb.Append(" | Status: ").Append(ddlStatus.SelectedItem.Text);
                doc.Add(new Paragraph(fsb.ToString(), FontFactory.GetFont(FontFactory.HELVETICA, 9f)) { SpacingAfter = 6f });

                /* Section A */
                doc.Add(new Paragraph("A) Gift Cards Directory", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10f)) { SpacingAfter = 4f });
                var tA = new PdfPTable(6) { WidthPercentage = 100f };
                tA.SetWidths(new float[] { 1.4f, 1.0f, 1.0f, 1.0f, 1.0f, .9f });
                AddHeader(tA, "Code");
                AddHeader(tA, "Created", true);
                AddHeader(tA, "Initial", true);
                AddHeader(tA, "Balance", true);
                AddHeader(tA, "Expiry");
                AddHeader(tA, "Status");

                decimal totInit = 0m, totBal = 0m;
                foreach (DataRow r in dtA.Rows)
                {
                    AddCell(tA, SafeStr(r["Code"], ""));
                    AddCell(tA, SafeDate(r["IssuedAtUtc"]));
                    var iv = SafeDec(r["InitialAmount"]); totInit += iv; AddCellNum(tA, iv);
                    var bal = SafeDec(r["Balance"]); totBal += bal; AddCellNum(tA, bal);
                    AddCell(tA, SafeDate(r["ExpiresAtUtc"]));
                    AddCell(tA, SafeStr(r["StatusText"], ""));
                }
                var totLbl = new PdfPCell(new Phrase("Totals", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f)))
                { Colspan = 2, HorizontalAlignment = Element.ALIGN_RIGHT, BackgroundColor = BaseColor.LIGHT_GRAY };
                tA.AddCell(totLbl); AddCellNum(tA, totInit, true); AddCellNum(tA, totBal, true); tA.AddCell(new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER }); tA.AddCell(new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });
                doc.Add(tA);

                /* Section B */
                doc.Add(new Paragraph("B) Transactions", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10f)) { SpacingBefore = 10f, SpacingAfter = 4f });
                var tB = new PdfPTable(5) { WidthPercentage = 100f };
                tB.SetWidths(new float[] { 1.3f, 1.4f, .9f, .9f, 1.6f });
                AddHeader(tB, "When (UTC)");
                AddHeader(tB, "Gift Card");
                AddHeader(tB, "Type");
                AddHeader(tB, "Amount", true);
                AddHeader(tB, "Ref/Note");

                decimal totTxn = 0m;
                foreach (DataRow r in dtB.Rows)
                {
                    AddCell(tB, SafeDateTimeMinute(r["CreatedAtUtc"]));
                    AddCell(tB, SafeStr(r["Code"], ""));
                    AddCell(tB, SafeStr(r["TxnType"], ""));
                    var amt = SafeDec(r["Amount"]); totTxn += amt; AddCellNum(tB, amt);
                    AddCell(tB, SafeStr(r["Reference"], ""));
                }
                var totTxnLbl = new PdfPCell(new Phrase("Total Amount", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f)))
                { Colspan = 3, HorizontalAlignment = Element.ALIGN_RIGHT, BackgroundColor = BaseColor.LIGHT_GRAY };
                tB.AddCell(totTxnLbl); AddCellNum(tB, totTxn, true); tB.AddCell(new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });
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
                Response.AddHeader("Content-Disposition", disp + "; filename=GiftCards.pdf");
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
        private static string SafeDate(object o)
        {
            if (o == null || o == DBNull.Value) return "";
            DateTime dt; if (DateTime.TryParse(Convert.ToString(o), out dt)) return dt.ToString("yyyy-MM-dd");
            return "";
        }
        private static string SafeDateTimeMinute(object o)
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

        private void Toast(string message)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), Guid.NewGuid().ToString(),
                "Toast(" + (message == null ? "''" : ("'" + message.Replace("'", "\\'") + "'")) + ");", true);
        }

        // If you want to define gvTxns columns in code instead of .aspx
        private void EnsureTxnGridColumns()
        {
            gvTxns.AutoGenerateColumns = false;
            gvTxns.Columns.Clear();
            gvTxns.Columns.Add(new BoundField { HeaderText = "When (UTC)", DataField = "CreatedAtUtc", DataFormatString = "{0:yyyy-MM-dd HH:mm}" });
            gvTxns.Columns.Add(new BoundField { HeaderText = "Gift Card", DataField = "Code" });
            gvTxns.Columns.Add(new BoundField { HeaderText = "Type", DataField = "TxnType" });
            gvTxns.Columns.Add(new BoundField { HeaderText = "Amount", DataField = "Amount", DataFormatString = "{0:N2}", HtmlEncode = false });
            gvTxns.Columns.Add(new BoundField { HeaderText = "Ref/Note", DataField = "Reference" });
        }
    }
}
