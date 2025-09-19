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
    public partial class SalesSummaryReport : System.Web.UI.Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            // §2: Required for WebForms validators in this project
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
                BindGrid();
            }
        }

        private void SetDefaultDates()
        {
            // Default: last 7 days (UTC)
            var todayUtc = DateTime.UtcNow.Date;
            var from = todayUtc.AddDays(-6); // inclusive
            var to = todayUtc;               // inclusive (will expand to end-of-day)
            txtFrom.Text = from.ToString("yyyy-MM-dd");
            txtTo.Text = to.ToString("yyyy-MM-dd");
        }

        private void BindShops()
        {
            ddlShop.Items.Clear();
            ddlShop.Items.Add(new System.Web.UI.WebControls.ListItem("(Any)", ""));
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(
                    "SELECT ShopId, Name FROM dbo.Shop WHERE IsActive=1 ORDER BY Name", con))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        ddlShop.Items.Add(new System.Web.UI.WebControls.ListItem(Convert.ToString(rd["Name"]), Convert.ToString(rd["ShopId"])));
                    }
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
                var sql = "SELECT RegisterId, Name FROM dbo.Register {0} ORDER BY Name";
                var where = "";
                var cmd = new SqlCommand();
                cmd.Connection = con;

                if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                {
                    where = "WHERE ShopId=@ShopId";
                    cmd.Parameters.AddWithValue("@ShopId", Convert.ToInt32(ddlShop.SelectedValue));
                }
                cmd.CommandText = string.Format(sql, where);
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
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
                using (var cmd = new SqlCommand(
                    "SELECT UserId, (FirstName + ' ' + LastName) AS FullName FROM dbo.[User] WHERE IsBlocked=0 ORDER BY FirstName, LastName", con))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        ddlCashier.Items.Add(new System.Web.UI.WebControls.ListItem(Convert.ToString(rd["FullName"]), Convert.ToString(rd["UserId"])));
                    }
                }
            }
        }

        protected void ddlShop_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindRegisters();
        }

        protected void btnApply_Click(object sender, EventArgs e)
        {
            gv.PageIndex = 0;
            BindGrid();
            Toast("Filters applied.");
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            txtSearch.Text = string.Empty;
            ddlShop.SelectedIndex = 0;
            ddlRegister.SelectedIndex = 0;
            ddlCashier.SelectedIndex = 0;
            ddlStatus.SelectedIndex = 0;
            SetDefaultDates();
            gv.PageIndex = 0;
            BindRegisters();
            BindGrid();
            Toast("Filters cleared.");
        }

        protected void gv_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gv.PageIndex = e.NewPageIndex;
            BindGrid();
        }

        protected void gv_DataBound(object sender, EventArgs e)
        {
            // Re-init Materialize after async databind (safety)
            ScriptManager.RegisterStartupScript(this, GetType(), "reinit", "initMaterialize();", true);
        }

        private void BindGrid()
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd))
            {
                Toast("Invalid date range.");
                return;
            }

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);

                var dt = new DataTable();
                using (var cmd = new SqlCommand(BuildQuery(out string where), con))
                {
                    AddQueryParams(cmd, fromUtc, toUtcEnd);

                    using (var da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }

                // Grid search (server-side LIKE on a few columns)
                var view = dt.DefaultView;
                var q = (txtSearch.Text ?? string.Empty).Trim();
                if (q.Length > 0)
                {
                    // simple contains filter
                    q = q.Replace("'", "''");
                    view.RowFilter = string.Format(
                        "DocNo LIKE '%{0}%' OR ShopName LIKE '%{0}%' OR RegisterName LIKE '%{0}%' OR CashierName LIKE '%{0}%'",
                        q);
                }

                gv.DataSource = view;
                gv.DataBind();

                // Totals
                decimal sub = 0, disc = 0, tax = 0, total = 0, paid = 0, due = 0;
                foreach (DataRowView r in view)
                {
                    sub += SafeDec(r["Subtotal"]);
                    disc += SafeDec(r["DiscountTotal"]);
                    tax += SafeDec(r["TaxTotal"]);
                    total += SafeDec(r["Total"]);
                    paid += SafeDec(r["AmountPaid"]);
                    due += SafeDec(r["BalanceDue"]);
                }
                lblSubtotal.Text = sub.ToString("N2");
                lblDiscounts.Text = disc.ToString("N2");
                lblTax.Text = tax.ToString("N2");
                lblTotal.Text = total.ToString("N2");
                lblPaid.Text = paid.ToString("N2");
                lblDue.Text = due.ToString("N2");
            }
        }

        private string BuildQuery(out string where)
        {
            // Pull rows from dbo.Sale with joins for Shop/Register/Cashier names
            // Using CreatedAtUtc as the inclusive date field (CompletedAtUtc may be NULL)
            var sb = new StringBuilder();
            sb.AppendLine("SELECT");
            sb.AppendLine("  s.SaleId, s.DocNo, s.Type, s.Status,");
            sb.AppendLine("  s.Subtotal, s.DiscountTotal, s.TaxTotal, s.Total, s.AmountPaid, s.BalanceDue,");
            sb.AppendLine("  s.CreatedAtUtc, s.CompletedAtUtc,");
            sb.AppendLine("  sh.Name AS ShopName,");
            sb.AppendLine("  r.Name AS RegisterName,");
            sb.AppendLine("  (u.FirstName + ' ' + u.LastName) AS CashierName");
            sb.AppendLine("FROM dbo.Sale s");
            sb.AppendLine("JOIN dbo.Shop sh ON sh.ShopId = s.ShopId");
            sb.AppendLine("LEFT JOIN dbo.Register r ON r.RegisterId = s.RegisterId");
            sb.AppendLine("LEFT JOIN dbo.[User] u ON u.UserId = s.CashierId");

            var w = new StringBuilder();
            w.Append("WHERE s.CreatedAtUtc >= @FromUtc AND s.CreatedAtUtc < @ToUtcEnd ");

            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                w.Append("AND s.ShopId = @ShopId ");
            if (!string.IsNullOrEmpty(ddlRegister.SelectedValue))
                w.Append("AND s.RegisterId = @RegisterId ");
            if (!string.IsNullOrEmpty(ddlCashier.SelectedValue))
                w.Append("AND s.CashierId = @CashierId ");
            if (!string.IsNullOrEmpty(ddlStatus.SelectedValue))
                w.Append("AND s.Status = @Status ");

            where = w.ToString();
            sb.AppendLine(where);
            sb.AppendLine("ORDER BY s.CreatedAtUtc DESC, s.SaleId DESC");

            return sb.ToString();
        }

        private void AddQueryParams(SqlCommand cmd, DateTime fromUtc, DateTime toUtcEnd)
        {
            cmd.Parameters.Add("@FromUtc", SqlDbType.DateTime2).Value = fromUtc;
            cmd.Parameters.Add("@ToUtcEnd", SqlDbType.DateTime2).Value = toUtcEnd; // exclusive end
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(ddlShop.SelectedValue);
            if (!string.IsNullOrEmpty(ddlRegister.SelectedValue))
                cmd.Parameters.Add("@RegisterId", SqlDbType.Int).Value = Convert.ToInt32(ddlRegister.SelectedValue);
            if (!string.IsNullOrEmpty(ddlCashier.SelectedValue))
                cmd.Parameters.Add("@CashierId", SqlDbType.Int).Value = Convert.ToInt32(ddlCashier.SelectedValue);
            if (!string.IsNullOrEmpty(ddlStatus.SelectedValue))
                cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = ddlStatus.SelectedValue;
        }

        private static decimal SafeDec(object o)
        {
            return (o == null || o == DBNull.Value) ? 0m : Convert.ToDecimal(o);
        }

        private bool TryGetDateRangeUtc(out DateTime fromUtc, out DateTime toUtcEndExclusive)
        {
            fromUtc = DateTime.UtcNow.Date.AddDays(-6);
            toUtcEndExclusive = DateTime.UtcNow.Date.AddDays(1);

            DateTime fromLocal, toLocal;
            // Inputs are yyyy-MM-dd (assumed UTC per label); treat as UTC dates
            if (!DateTime.TryParseExact(txtFrom.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out fromLocal))
                return false;
            if (!DateTime.TryParseExact(txtTo.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out toLocal))
                return false;

            // start inclusive at 00:00, end exclusive at next day 00:00
            fromUtc = new DateTime(fromLocal.Year, fromLocal.Month, fromLocal.Day, 0, 0, 0, DateTimeKind.Utc);
            var toInclusive = new DateTime(toLocal.Year, toLocal.Month, toLocal.Day, 0, 0, 0, DateTimeKind.Utc);
            toUtcEndExclusive = toInclusive.AddDays(1);
            return true;
        }

        protected void btnCsv_Click(object sender, EventArgs e)
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd)) { Toast("Invalid date range."); return; }

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildQuery(out string where), con))
                {
                    AddQueryParams(cmd, fromUtc, toUtcEnd);
                    using (var rd = cmd.ExecuteReader())
                    {
                        Response.Clear();
                        Response.ContentType = "text/csv";
                        Response.AddHeader("Content-Disposition", "attachment; filename=SalesSummary.csv");
                        // UTF-8 BOM
                        Response.OutputStream.WriteByte(0xEF);
                        Response.OutputStream.WriteByte(0xBB);
                        Response.OutputStream.WriteByte(0xBF);

                        var cols = new[] { "CreatedAtUtc", "CompletedAtUtc", "DocNo", "Type", "Status", "ShopName", "RegisterName", "CashierName", "Subtotal", "DiscountTotal", "TaxTotal", "Total", "AmountPaid", "BalanceDue" };
                        WriteCsvLine(Response, cols);

                        while (rd.Read())
                        {
                            var fields = cols.Select(c => rd[c]).ToArray();
                            WriteCsvLine(Response, fields);
                        }
                        Response.End();
                    }
                }
            }
        }

        private static void WriteCsvLine(HttpResponse response, object[] values)
        {
            // RFC-4180 quoting, CRLF
            var sb = new StringBuilder();
            for (int i = 0; i < values.Length; i++)
            {
                if (i > 0) sb.Append(",");
                var s = values[i] == null || values[i] == DBNull.Value ? "" : Convert.ToString(values[i], CultureInfo.InvariantCulture);
                double d;
                decimal m;
                // leave numeric unquoted; quote others
                if (double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out d) ||
                    decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out m))
                {
                    sb.Append(s);
                }
                else
                {
                    sb.Append("\"").Append(s.Replace("\"", "\"\"")).Append("\"");
                }
            }
            sb.Append("\r\n");
            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            response.OutputStream.Write(bytes, 0, bytes.Length);
        }

        protected void btnPdf_Click(object sender, EventArgs e)
        {
            GeneratePdf(openInline: false);
        }

        protected void btnPrint_Click(object sender, EventArgs e)
        {
            GeneratePdf(openInline: true);
        }

        private void GeneratePdf(bool openInline)
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd)) { Toast("Invalid date range."); return; }

            // Fetch data table
            DataTable dt = new DataTable();
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildQuery(out string where), con))
                {
                    AddQueryParams(cmd, fromUtc, toUtcEnd);
                    using (var da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }

            // Pull branding from default receipt template (logo/name/address)
            string headerName = "Boutique";
            string address1 = "", address2 = "", phone = "", taxNo = "";
            byte[] logoBytes = null;
            string logoContentType = null;

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(
                    "SELECT TOP 1 HeaderName, AddressLine1, AddressLine2, Phone, TaxRegNo, LogoImage, LogoContentType FROM dbo.ReceiptTemplate WHERE IsDefault=1 ORDER BY ReceiptTemplateId DESC",
                    con))
                using (var rd = cmd.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        headerName = SafeStr(rd["HeaderName"], headerName);
                        address1 = SafeStr(rd["AddressLine1"], "");
                        address2 = SafeStr(rd["AddressLine2"], "");
                        phone = SafeStr(rd["Phone"], "");
                        taxNo = SafeStr(rd["TaxRegNo"], "");
                        if (rd["LogoImage"] != DBNull.Value)
                        {
                            logoBytes = (byte[])rd["LogoImage"];
                            logoContentType = SafeStr(rd["LogoContentType"], "image/png");
                        }
                    }
                }
            }

            using (var ms = new MemoryStream())
            {
                var doc = new Document(PageSize.A4, 36f, 36f, 48f, 36f);
                var writer = PdfWriter.GetInstance(doc, ms);
                doc.Open();

                // Header: logo + shop details
                var tableHeader = new PdfPTable(2);
                tableHeader.WidthPercentage = 100f;
                tableHeader.SetWidths(new float[] { 1f, 3f });

                if (logoBytes != null && logoBytes.Length > 0)
                {
                    var img = Image.GetInstance(logoBytes);
                    img.ScaleToFit(80f, 80f);
                    var cellImg = new PdfPCell(img);
                    cellImg.Border = Rectangle.NO_BORDER;
                    tableHeader.AddCell(cellImg);
                }
                else
                {
                    var cellEmpty = new PdfPCell(new Phrase(""));
                    cellEmpty.Border = Rectangle.NO_BORDER;
                    tableHeader.AddCell(cellEmpty);
                }

                var headerText = new Paragraph(headerName, FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14f));
                headerText.SpacingAfter = 2f;
                var lines = new Paragraph(
                    (address1 ?? "") + (string.IsNullOrEmpty(address2) ? "" : "\n" + address2) +
                    (string.IsNullOrEmpty(phone) ? "" : "\n" + phone) +
                    (string.IsNullOrEmpty(taxNo) ? "" : "\nTax#: " + taxNo),
                    FontFactory.GetFont(FontFactory.HELVETICA, 9f));

                var cellInfo = new PdfPCell();
                cellInfo.Border = Rectangle.NO_BORDER;
                cellInfo.AddElement(headerText);
                cellInfo.AddElement(lines);
                tableHeader.AddCell(cellInfo);

                doc.Add(tableHeader);
                doc.Add(new Paragraph("Sales Summary", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12f)) { SpacingBefore = 8f, SpacingAfter = 2f });

                // Filters summary
                var sbFilter = new StringBuilder();
                sbFilter.Append("Date (UTC): ").Append(txtFrom.Text).Append(" to ").Append(txtTo.Text);
                if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) sbFilter.Append(" | Shop: ").Append(ddlShop.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlRegister.SelectedValue)) sbFilter.Append(" | Register: ").Append(ddlRegister.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlCashier.SelectedValue)) sbFilter.Append(" | Cashier: ").Append(ddlCashier.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlStatus.SelectedValue)) sbFilter.Append(" | Status: ").Append(ddlStatus.SelectedItem.Text);
                doc.Add(new Paragraph(sbFilter.ToString(), FontFactory.GetFont(FontFactory.HELVETICA, 9f)) { SpacingAfter = 6f });

                // Table
                var table = new PdfPTable(13);
                table.WidthPercentage = 100f;
                table.SetWidths(new float[] { 1.4f, 1.4f, 1.2f, 0.9f, 1.0f, 1.2f, 1.1f, 1.1f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f });

                AddHeader(table, "Created");
                AddHeader(table, "Completed");
                AddHeader(table, "Doc No");
                AddHeader(table, "Type");
                AddHeader(table, "Status");
                AddHeader(table, "Shop");
                AddHeader(table, "Register");
                AddHeader(table, "Cashier");
                AddHeader(table, "Subtotal", true);
                AddHeader(table, "Discounts", true);
                AddHeader(table, "Tax", true);
                AddHeader(table, "Total", true);
                AddHeader(table, "Paid", true);

                decimal sub = 0, disc = 0, tax = 0, tot = 0, paid = 0, due = 0;
                foreach (DataRow r in dt.Rows)
                {
                    AddCell(table, FmtDt(r["CreatedAtUtc"]));
                    AddCell(table, FmtDt(r["CompletedAtUtc"]));
                    AddCell(table, SafeStr(r["DocNo"], ""));
                    AddCell(table, SafeStr(r["Type"], ""));
                    AddCell(table, SafeStr(r["Status"], ""));
                    AddCell(table, SafeStr(r["ShopName"], ""));
                    AddCell(table, SafeStr(r["RegisterName"], ""));
                    AddCell(table, SafeStr(r["CashierName"], ""));
                    AddCellNum(table, SafeDec(r["Subtotal"]));
                    AddCellNum(table, SafeDec(r["DiscountTotal"]));
                    AddCellNum(table, SafeDec(r["TaxTotal"]));
                    AddCellNum(table, SafeDec(r["Total"]));
                    AddCellNum(table, SafeDec(r["AmountPaid"]));

                    sub += SafeDec(r["Subtotal"]);
                    disc += SafeDec(r["DiscountTotal"]);
                    tax += SafeDec(r["TaxTotal"]);
                    tot += SafeDec(r["Total"]);
                    paid += SafeDec(r["AmountPaid"]);
                    due += SafeDec(r["BalanceDue"]);
                }

                // Totals row
                var totals = new PdfPCell(new Phrase("Totals", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f)));
                totals.Colspan = 8;
                totals.HorizontalAlignment = Element.ALIGN_RIGHT;
                totals.BackgroundColor = BaseColor.LIGHT_GRAY;
                table.AddCell(totals);
                AddCellNum(table, sub, true);
                AddCellNum(table, disc, true);
                AddCellNum(table, tax, true);
                AddCellNum(table, tot, true);
                AddCellNum(table, paid, true);

                doc.Add(table);

                doc.Add(new Paragraph("Generated at (UTC): " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm"),
                    FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, 8f))
                { SpacingBefore = 6f });

                doc.Close();

                var bytes = ms.ToArray();
                Response.Clear();
                Response.ContentType = "application/pdf";
                var disp = openInline ? "inline" : "attachment";
                Response.AddHeader("Content-Disposition", disp + "; filename=SalesSummary.pdf");
                Response.BinaryWrite(bytes);
                Response.End();
            }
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
            var cell = new PdfPCell(new Phrase(value.ToString("N2"), font));
            cell.HorizontalAlignment = Element.ALIGN_RIGHT;
            tbl.AddCell(cell);
        }

        private static string FmtDt(object o)
        {
            if (o == null || o == DBNull.Value) return "";
            var d = Convert.ToDateTime(o);
            return d.ToString("yyyy-MM-dd HH:mm");
        }

        private static string SafeStr(object o, string def)
        {
            return (o == null || o == DBNull.Value) ? def : Convert.ToString(o);
        }

        private void Toast(string message)
        {
            // §2 Toast helper hook
            ScriptManager.RegisterStartupScript(this, GetType(), Guid.NewGuid().ToString(),
                "Toast(" + (message == null ? "''" : ("'" + message.Replace("'", "\\'") + "'")) + ");", true);
        }
    }
}
