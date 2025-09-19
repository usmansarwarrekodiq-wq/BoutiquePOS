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
    public partial class LoyaltyReport : System.Web.UI.Page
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
                BindCustomers();
                BindTiers();
                BindGrids();
            }
        }

        private void SetDefaultDates()
        {
            var todayUtc = DateTime.UtcNow.Date;
            txtFrom.Text = todayUtc.AddDays(-6).ToString("yyyy-MM-dd");
            txtTo.Text = todayUtc.ToString("yyyy-MM-dd");
        }

        /* ========== Filter bindings ========== */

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

        private void BindCustomers()
        {
            ddlCustomer.Items.Clear();
            ddlCustomer.Items.Add(new System.Web.UI.WebControls.ListItem("(Any)", ""));
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand("SELECT CustomerId, (FirstName + ' ' + LastName) AS FullName FROM dbo.Customer WHERE IsActive=1 ORDER BY FirstName, LastName", con))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                        ddlCustomer.Items.Add(new System.Web.UI.WebControls.ListItem(Convert.ToString(rd["FullName"]), Convert.ToString(rd["CustomerId"])));
                }
            }
        }

        private void BindTiers()
        {
            ddlTier.Items.Clear();
            ddlTier.Items.Add(new System.Web.UI.WebControls.ListItem("(Any)", ""));
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand("SELECT LoyaltyTierId, Name FROM dbo.LoyaltyTier ORDER BY Name", con))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                        ddlTier.Items.Add(new System.Web.UI.WebControls.ListItem(Convert.ToString(rd["Name"]), Convert.ToString(rd["LoyaltyTierId"])));
                }
            }
        }

        protected void ddlShop_SelectedIndexChanged(object sender, EventArgs e)
        {
            // If tiers are shop-scoped in your data, rebind tiers by shop here.
        }

        /* ========== Events ========== */

        protected void btnApply_Click(object sender, EventArgs e)
        {
            gvAccounts.PageIndex = 0;
            gvTxns.PageIndex = 0;
            BindGrids();
            Toast("Filters applied.");
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            ddlShop.SelectedIndex = 0;
            ddlCustomer.SelectedIndex = 0;
            ddlTier.SelectedIndex = 0;
            txtSearch.Text = string.Empty;
            SetDefaultDates();
            gvAccounts.PageIndex = 0;
            gvTxns.PageIndex = 0;
            BindGrids();
            Toast("Filters cleared.");
        }

        protected void gvAccounts_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvAccounts.PageIndex = e.NewPageIndex;
            BindAccountsGrid();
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

        protected void gvAccounts_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;
            var tier = Convert.ToString(DataBinder.Eval(e.Row.DataItem, "TierName"));
            if (!string.IsNullOrEmpty(tier))
                e.Row.Cells[3].Text = "<span class='chip-tier'>" + tier + "</span>";
        }

        /* ========== Data helpers ========== */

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
            BindAccountsGrid();
            BindTransactionsGrid();
        }

        /* ===== A) Accounts summary ===== */

        private string BuildAccountsSql()
        {
            // Earned = sum of positive deltas in range; Redeemed = sum of negative deltas (absolute) in range.
            var sb = new StringBuilder();
            sb.AppendLine(@"
WITH acct AS (
    SELECT 
        la.LoyaltyAccountId,
        la.CustomerId,
        la.ShopId,
        la.PointsBalance AS Balance,
        la.TierId
    FROM dbo.LoyaltyAccount la
),
earned AS (
    SELECT t.LoyaltyAccountId, SUM(CASE WHEN t.PointsDelta > 0 THEN t.PointsDelta ELSE 0 END) AS PointsEarned
    FROM dbo.LoyaltyTxn t
    WHERE t.CreatedAtUtc >= @FromUtc AND t.CreatedAtUtc < @ToUtcEnd
    GROUP BY t.LoyaltyAccountId
),
redeem AS (
    SELECT t.LoyaltyAccountId, SUM(CASE WHEN t.PointsDelta < 0 THEN -t.PointsDelta ELSE 0 END) AS PointsRedeemed
    FROM dbo.LoyaltyTxn t
    WHERE t.CreatedAtUtc >= @FromUtc AND t.CreatedAtUtc < @ToUtcEnd
    GROUP BY t.LoyaltyAccountId
)
SELECT 
    c.FirstName + ' ' + c.LastName AS CustomerName,
    c.Email,
    s.Name AS ShopName,
    lt.Name AS TierName,
    a.Balance,
    ISNULL(e.PointsEarned,0) AS PointsEarned,
    ISNULL(r.PointsRedeemed,0) AS PointsRedeemed,
    ISNULL(e.PointsEarned,0) - ISNULL(r.PointsRedeemed,0) AS NetPoints
FROM acct a
JOIN dbo.Customer c ON c.CustomerId = a.CustomerId
LEFT JOIN dbo.Shop s ON s.ShopId = a.ShopId
LEFT JOIN dbo.LoyaltyTier lt ON lt.LoyaltyTierId = a.TierId
LEFT JOIN earned e ON e.LoyaltyAccountId = a.LoyaltyAccountId
LEFT JOIN redeem r ON r.LoyaltyAccountId = a.LoyaltyAccountId
WHERE c.IsActive = 1");
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) sb.Append(" AND a.ShopId=@ShopId");
            if (!string.IsNullOrEmpty(ddlCustomer.SelectedValue)) sb.Append(" AND a.CustomerId=@CustomerId");
            if (!string.IsNullOrEmpty(ddlTier.SelectedValue)) sb.Append(" AND a.TierId=@TierId");
            sb.AppendLine(" ORDER BY CustomerName");
            return sb.ToString();
        }

        private void BindAccountsParams(SqlCommand cmd, DateTime fromUtc, DateTime toUtcEnd)
        {
            cmd.Parameters.Add("@FromUtc", SqlDbType.DateTime2).Value = fromUtc;
            cmd.Parameters.Add("@ToUtcEnd", SqlDbType.DateTime2).Value = toUtcEnd;
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(ddlShop.SelectedValue);
            if (!string.IsNullOrEmpty(ddlCustomer.SelectedValue))
                cmd.Parameters.Add("@CustomerId", SqlDbType.Int).Value = Convert.ToInt32(ddlCustomer.SelectedValue);
            if (!string.IsNullOrEmpty(ddlTier.SelectedValue))
                cmd.Parameters.Add("@TierId", SqlDbType.Int).Value = Convert.ToInt32(ddlTier.SelectedValue);
        }

        private void BindAccountsGrid()
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd)) Toast("Invalid dates; using defaults.");

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildAccountsSql(), con))
                {
                    BindAccountsParams(cmd, fromUtc, toUtcEnd);
                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);

                    // search on name/email
                    var view = dt.DefaultView;
                    var q = (txtSearch.Text ?? string.Empty).Trim();
                    if (q.Length > 0)
                    {
                        q = q.Replace("'", "''");
                        view.RowFilter = string.Format("CustomerName LIKE '%{0}%' OR Email LIKE '%{0}%'", q);
                    }

                    gvAccounts.DataSource = view;
                    gvAccounts.DataBind();
                }
            }
        }

        /* ===== B) Transactions ===== */

        private string BuildTransactionsSql()
        {
            var sb = new StringBuilder();
            sb.AppendLine(@"
SELECT 
    t.LoyaltyTxnId,
    t.CreatedAtUtc,
    c.FirstName + ' ' + c.LastName AS CustomerName,
    s.Name AS ShopName,
    lt.Name AS TierName,
    t.PointsDelta,
    t.Reason,
    COALESCE(t.RefTable + '#' + CONVERT(varchar(12), t.RefId), '') AS Ref
FROM dbo.LoyaltyTxn t
JOIN dbo.LoyaltyAccount la ON la.LoyaltyAccountId = t.LoyaltyAccountId
JOIN dbo.Customer c ON c.CustomerId = la.CustomerId
LEFT JOIN dbo.Shop s ON s.ShopId = la.ShopId
LEFT JOIN dbo.LoyaltyTier lt ON lt.LoyaltyTierId = la.TierId
WHERE t.CreatedAtUtc >= @FromUtc AND t.CreatedAtUtc < @ToUtcEnd");
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) sb.Append(" AND la.ShopId=@ShopId");
            if (!string.IsNullOrEmpty(ddlCustomer.SelectedValue)) sb.Append(" AND la.CustomerId=@CustomerId");
            if (!string.IsNullOrEmpty(ddlTier.SelectedValue)) sb.Append(" AND la.TierId=@TierId");
            sb.AppendLine(" ORDER BY t.CreatedAtUtc DESC, t.LoyaltyTxnId DESC");
            return sb.ToString();
        }

        private void BindTransactionsParams(SqlCommand cmd, DateTime fromUtc, DateTime toUtcEnd)
        {
            cmd.Parameters.Add("@FromUtc", SqlDbType.DateTime2).Value = fromUtc;
            cmd.Parameters.Add("@ToUtcEnd", SqlDbType.DateTime2).Value = toUtcEnd;
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(ddlShop.SelectedValue);
            if (!string.IsNullOrEmpty(ddlCustomer.SelectedValue))
                cmd.Parameters.Add("@CustomerId", SqlDbType.Int).Value = Convert.ToInt32(ddlCustomer.SelectedValue);
            if (!string.IsNullOrEmpty(ddlTier.SelectedValue))
                cmd.Parameters.Add("@TierId", SqlDbType.Int).Value = Convert.ToInt32(ddlTier.SelectedValue);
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
                    gvTxns.DataSource = dt;
                    gvTxns.DataBind();
                }
            }
        }

        /* ========== Exports ========== */

        protected void btnCsv_Click(object sender, EventArgs e)
        {
            DateTime fromUtc, toUtcEnd;
            TryGetDateRangeUtc(out fromUtc, out toUtcEnd);

            var dtA = GetTable(BuildAccountsSql(), cmd => BindAccountsParams(cmd, fromUtc, toUtcEnd));
            var dtB = GetTable(BuildTransactionsSql(), cmd => BindTransactionsParams(cmd, fromUtc, toUtcEnd));

            Response.Clear();
            Response.Buffer = true;
            Response.ContentType = "text/csv";
            Response.AddHeader("Content-Disposition", "attachment; filename=Loyalty.csv");
            Response.Cache.SetCacheability(HttpCacheability.NoCache);

            // UTF-8 BOM
            Response.OutputStream.WriteByte(0xEF);
            Response.OutputStream.WriteByte(0xBB);
            Response.OutputStream.WriteByte(0xBF);

            // Section A
            WriteCsvLine(Response, new object[] { "Loyalty Accounts Summary" });
            WriteCsvLine(Response, new object[] { "Customer", "Email", "Shop", "Tier", "Balance", "Earned", "Redeemed", "Net" });
            foreach (DataRow r in dtA.Rows)
                WriteCsvLine(Response, new object[] {
                    r["CustomerName"], r["Email"], r["ShopName"], r["TierName"], r["Balance"], r["PointsEarned"], r["PointsRedeemed"], r["NetPoints"]
                });
            Response.OutputStream.Write(Encoding.UTF8.GetBytes("\r\n"), 0, 2);

            // Section B
            WriteCsvLine(Response, new object[] { "Loyalty Transactions" });
            WriteCsvLine(Response, new object[] { "When (UTC)", "Customer", "Shop", "Tier", "Δ Points", "Reason", "Ref" });
            foreach (DataRow r in dtB.Rows)
                WriteCsvLine(Response, new object[] {
                    r["CreatedAtUtc"], r["CustomerName"], r["ShopName"], r["TierName"], r["PointsDelta"], r["Reason"], r["Ref"]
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

            var dtA = GetTable(BuildAccountsSql(), cmd => BindAccountsParams(cmd, fromUtc, toUtcEnd));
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
                var doc = new Document(PageSize.A4.Rotate(), 36f, 36f, 48f, 36f); // landscape fits both sections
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

                // Title + filters
                doc.Add(new Paragraph("Loyalty", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12f)) { SpacingBefore = 8f, SpacingAfter = 2f });
                var fsb = new StringBuilder();
                fsb.Append("Date (UTC): ").Append(txtFrom.Text).Append(" to ").Append(txtTo.Text);
                if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) fsb.Append(" | Shop: ").Append(ddlShop.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlCustomer.SelectedValue)) fsb.Append(" | Customer: ").Append(ddlCustomer.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlTier.SelectedValue)) fsb.Append(" | Tier: ").Append(ddlTier.SelectedItem.Text);
                doc.Add(new Paragraph(fsb.ToString(), FontFactory.GetFont(FontFactory.HELVETICA, 9f)) { SpacingAfter = 6f });

                /* Section A */
                doc.Add(new Paragraph("A) Loyalty Accounts Summary", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10f)) { SpacingAfter = 4f });
                var tA = new PdfPTable(8) { WidthPercentage = 100f };
                tA.SetWidths(new float[] { 1.6f, 1.9f, 1.2f, 1.0f, .9f, .9f, .9f, .9f });
                AddHeader(tA, "Customer");
                AddHeader(tA, "Email");
                AddHeader(tA, "Shop");
                AddHeader(tA, "Tier");
                AddHeader(tA, "Balance", true);
                AddHeader(tA, "Earned", true);
                AddHeader(tA, "Redeemed", true);
                AddHeader(tA, "Net", true);

                decimal totBal = 0m, totEarn = 0m, totRedeem = 0m, totNet = 0m;
                foreach (DataRow r in dtA.Rows)
                {
                    AddCell(tA, SafeStr(r["CustomerName"], ""));
                    AddCell(tA, SafeStr(r["Email"], ""));
                    AddCell(tA, SafeStr(r["ShopName"], ""));
                    AddCell(tA, SafeStr(r["TierName"], ""));
                    var bal = SafeDec(r["Balance"]); totBal += bal; AddCellNum(tA, bal);
                    var er = SafeDec(r["PointsEarned"]); totEarn += er; AddCellNum(tA, er);
                    var rd = SafeDec(r["PointsRedeemed"]); totRedeem += rd; AddCellNum(tA, rd);
                    var net = SafeDec(r["NetPoints"]); totNet += net; AddCellNum(tA, net);
                }
                var totLbl = new PdfPCell(new Phrase("Totals", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f)))
                { Colspan = 4, HorizontalAlignment = Element.ALIGN_RIGHT, BackgroundColor = BaseColor.LIGHT_GRAY };
                tA.AddCell(totLbl); AddCellNum(tA, totBal, true); AddCellNum(tA, totEarn, true); AddCellNum(tA, totRedeem, true); AddCellNum(tA, totNet, true);
                doc.Add(tA);

                /* Section B */
                doc.Add(new Paragraph("B) Loyalty Transactions", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10f)) { SpacingBefore = 10f, SpacingAfter = 4f });
                var tB = new PdfPTable(7) { WidthPercentage = 100f };
                tB.SetWidths(new float[] { 1.3f, 1.6f, 1.0f, 1.0f, .9f, 1.4f, 1.2f });
                AddHeader(tB, "When (UTC)");
                AddHeader(tB, "Customer");
                AddHeader(tB, "Shop");
                AddHeader(tB, "Tier");
                AddHeader(tB, "Δ Points", true);
                AddHeader(tB, "Reason");
                AddHeader(tB, "Ref");

                decimal totDelta = 0m;
                foreach (DataRow r in dtB.Rows)
                {
                    AddCell(tB, Convert.ToDateTime(r["CreatedAtUtc"]).ToString("yyyy-MM-dd HH:mm"));
                    AddCell(tB, SafeStr(r["CustomerName"], ""));
                    AddCell(tB, SafeStr(r["ShopName"], ""));
                    AddCell(tB, SafeStr(r["TierName"], ""));
                    var d = SafeDec(r["PointsDelta"]); totDelta += d; AddCellNum(tB, d);
                    AddCell(tB, SafeStr(r["Reason"], ""));
                    AddCell(tB, SafeStr(r["Ref"], ""));
                }
                var totDeltaLbl = new PdfPCell(new Phrase("Total Δ Points", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f)))
                { Colspan = 4, HorizontalAlignment = Element.ALIGN_RIGHT, BackgroundColor = BaseColor.LIGHT_GRAY };
                tB.AddCell(totDeltaLbl); AddCellNum(tB, totDelta, true); tB.AddCell(new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER }); tB.AddCell(new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });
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
                Response.AddHeader("Content-Disposition", disp + "; filename=Loyalty.pdf");
                Response.Cache.SetCacheability(HttpCacheability.NoCache);
                Response.BinaryWrite(bytes);
                Response.Flush();
                HttpContext.Current.ApplicationInstance.CompleteRequest();
            }
        }

        /* ===== Shared ===== */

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
    }
}
