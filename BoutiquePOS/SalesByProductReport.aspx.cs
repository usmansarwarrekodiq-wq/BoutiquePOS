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
    public partial class SalesByProductReport : System.Web.UI.Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            // §2
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                SetDefaultDates();
                BindShops();
                BindCategories();
                BindProducts();
                BindCashiers();
                BindGrid();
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
                    {
                        ddlShop.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(rd["Name"]), Convert.ToString(rd["ShopId"])));
                    }
                }
            }
        }

        private void BindCategories()
        {
            ddlCategory.Items.Clear();
            ddlCategory.Items.Add(new System.Web.UI.WebControls.ListItem("(Any)", ""));
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand("SELECT CategoryId, Name FROM dbo.Category WHERE IsActive=1 ORDER BY Name", con))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        ddlCategory.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(rd["Name"]), Convert.ToString(rd["CategoryId"])));
                    }
                }
            }
        }

        private void BindProducts()
        {
            ddlProduct.Items.Clear();
            ddlProduct.Items.Add(new System.Web.UI.WebControls.ListItem("(Any)", ""));
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand("SELECT ProductId, Name FROM dbo.Product WHERE IsActive=1 ORDER BY Name", con))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        ddlProduct.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(rd["Name"]), Convert.ToString(rd["ProductId"])));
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
                    "SELECT UserId,(FirstName+' '+LastName) AS FullName FROM dbo.[User] WHERE IsBlocked=0 ORDER BY FirstName, LastName", con))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        ddlCashier.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(rd["FullName"]), Convert.ToString(rd["UserId"])));
                    }
                }
            }
        }

        protected void ddlShop_SelectedIndexChanged(object sender, EventArgs e)
        {
            // If you later filter products/categories by shop, do it here.
        }

        protected void btnApply_Click(object sender, EventArgs e)
        {
            gv.PageIndex = 0;
            BindGrid();
            Toast("Filters applied.");
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            ddlShop.SelectedIndex = 0;
            ddlCategory.SelectedIndex = 0;
            ddlProduct.SelectedIndex = 0;
            ddlCashier.SelectedIndex = 0;
            SetDefaultDates();
            gv.PageIndex = 0;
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
            ScriptManager.RegisterStartupScript(this, GetType(), "reinit", "initMaterialize();", true);
        }

        private bool TryGetDateRangeUtc(out DateTime fromUtc, out DateTime toUtcEnd)
        {
            DateTime from, to;
            if (!DateTime.TryParseExact(txtFrom.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out from) ||
                !DateTime.TryParseExact(txtTo.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out to))
            {
                fromUtc = DateTime.UtcNow.Date.AddDays(-6);
                toUtcEnd = DateTime.UtcNow.Date.AddDays(1);
                return false;
            }
            fromUtc = new DateTime(from.Year, from.Month, from.Day, 0, 0, 0, DateTimeKind.Utc);
            toUtcEnd = new DateTime(to.Year, to.Month, to.Day, 0, 0, 0, DateTimeKind.Utc).AddDays(1);
            return true;
        }

        private string BuildSql()
        {
            // Group by product/variant/category for COMPLETED sales within date range
            var sql = new StringBuilder();
            sql.AppendLine(@"
SELECT p.Name AS ProductName,
       pv.VariantSku,
       c.Name AS CategoryName,
       SUM(sl.Qty)                         AS Qty,
       SUM(sl.UnitPrice * sl.Qty)          AS Subtotal,
       SUM(sl.DiscountAmount)              AS DiscountTotal,
       SUM(sl.TaxAmount)                   AS TaxTotal,
       SUM(sl.LineTotal)                   AS Total
FROM dbo.Sale s
JOIN dbo.SaleLine sl       ON sl.SaleId = s.SaleId
JOIN dbo.ProductVariant pv ON pv.VariantId = sl.VariantId
JOIN dbo.Product p         ON p.ProductId = pv.ProductId
LEFT JOIN dbo.ProductCategory pc ON pc.ProductId = p.ProductId
LEFT JOIN dbo.Category c         ON c.CategoryId = pc.CategoryId
WHERE s.CreatedAtUtc >= @FromUtc AND s.CreatedAtUtc < @ToUtcEnd
  AND s.Status = 'COMPLETED'");
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) sql.Append(" AND s.ShopId=@ShopId");
            if (!string.IsNullOrEmpty(ddlCategory.SelectedValue)) sql.Append(" AND c.CategoryId=@CategoryId");
            if (!string.IsNullOrEmpty(ddlProduct.SelectedValue)) sql.Append(" AND p.ProductId=@ProductId");
            if (!string.IsNullOrEmpty(ddlCashier.SelectedValue)) sql.Append(" AND s.CashierId=@CashierId");
            sql.AppendLine(@"
GROUP BY p.Name, pv.VariantSku, c.Name
ORDER BY p.Name");
            return sql.ToString();
        }

        private void BindParams(SqlCommand cmd, DateTime fromUtc, DateTime toUtcEnd)
        {
            cmd.Parameters.Add("@FromUtc", SqlDbType.DateTime2).Value = fromUtc;
            cmd.Parameters.Add("@ToUtcEnd", SqlDbType.DateTime2).Value = toUtcEnd;
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(ddlShop.SelectedValue);
            if (!string.IsNullOrEmpty(ddlCategory.SelectedValue))
                cmd.Parameters.Add("@CategoryId", SqlDbType.Int).Value = Convert.ToInt32(ddlCategory.SelectedValue);
            if (!string.IsNullOrEmpty(ddlProduct.SelectedValue))
                cmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = Convert.ToInt32(ddlProduct.SelectedValue);
            if (!string.IsNullOrEmpty(ddlCashier.SelectedValue))
                cmd.Parameters.Add("@CashierId", SqlDbType.Int).Value = Convert.ToInt32(ddlCashier.SelectedValue);
        }

        private void BindGrid()
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd))
            {
                Toast("Invalid dates; using defaults.");
            }

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildSql(), con))
                {
                    BindParams(cmd, fromUtc, toUtcEnd);
                    DataTable dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);
                    gv.DataSource = dt;
                    gv.DataBind();
                }
            }
        }

        /* =========================
           ===== Exports (CSV) =====
           ========================= */

        protected void btnCsv_Click(object sender, EventArgs e)
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd)) { Toast("Invalid date range."); return; }

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildSql(), con))
                {
                    BindParams(cmd, fromUtc, toUtcEnd);
                    using (var rd = cmd.ExecuteReader())
                    {
                        Response.Clear();
                        Response.Buffer = true;
                        Response.ContentType = "text/csv";
                        Response.AddHeader("Content-Disposition", "attachment; filename=SalesByProduct.csv");
                        Response.Cache.SetCacheability(HttpCacheability.NoCache);

                        // UTF-8 BOM
                        Response.OutputStream.WriteByte(0xEF);
                        Response.OutputStream.WriteByte(0xBB);
                        Response.OutputStream.WriteByte(0xBF);

                        var cols = new[] { "ProductName", "VariantSku", "CategoryName", "Qty", "Subtotal", "DiscountTotal", "TaxTotal", "Total" };
                        WriteCsvLine(Response, cols.Cast<object>().ToArray());
                        while (rd.Read())
                        {
                            object[] row = new object[cols.Length];
                            for (int i = 0; i < cols.Length; i++) row[i] = rd[cols[i]];
                            WriteCsvLine(Response, row);
                        }
                        Response.Flush();
                        HttpContext.Current.ApplicationInstance.CompleteRequest();
                    }
                }
            }
        }

        private static void WriteCsvLine(HttpResponse response, object[] values)
        {
            // RFC-4180 quoting, CRLF; numeric unquoted ok
            var sb = new StringBuilder();
            for (int i = 0; i < values.Length; i++)
            {
                if (i > 0) sb.Append(",");
                var s = (values[i] == null || values[i] == DBNull.Value) ? "" : Convert.ToString(values[i], CultureInfo.InvariantCulture);
                decimal m; double d;
                if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out m) ||
                    double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out d))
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

        /* ========================
           ===== Exports PDF  =====
           ======================== */

        protected void btnPdf_Click(object sender, EventArgs e) { ExportPdf(false); }
        protected void btnPrint_Click(object sender, EventArgs e) { ExportPdf(true); }

        private void ExportPdf(bool openInline)
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd)) { Toast("Invalid date range."); return; }

            // data
            DataTable dt = new DataTable();
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildSql(), con))
                {
                    BindParams(cmd, fromUtc, toUtcEnd);
                    new SqlDataAdapter(cmd).Fill(dt);
                }
            }

            // branding from ReceiptTemplate (default)
            string headerName = "Boutique";
            string address1 = "", address2 = "", phone = "", taxNo = "";
            byte[] logoBytes = null;

            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(
                    "SELECT TOP 1 HeaderName, AddressLine1, AddressLine2, Phone, TaxRegNo, LogoImage FROM dbo.ReceiptTemplate WHERE IsDefault=1 ORDER BY ReceiptTemplateId DESC",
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
                            logoBytes = (byte[])rd["LogoImage"];
                    }
                }
            }

            // build PDF
            using (var ms = new MemoryStream())
            {
                var doc = new Document(PageSize.A4, 36f, 36f, 48f, 36f);
                PdfWriter.GetInstance(doc, ms);
                doc.Open();

                // Header: logo + details
                var hdr = new PdfPTable(2) { WidthPercentage = 100f };
                hdr.SetWidths(new float[] { 1f, 3f });
                if (logoBytes != null && logoBytes.Length > 0)
                {
                    var img = Image.GetInstance(logoBytes);
                    img.ScaleToFit(80f, 80f);
                    var cellImg = new PdfPCell(img) { Border = Rectangle.NO_BORDER };
                    hdr.AddCell(cellImg);
                }
                else
                {
                    hdr.AddCell(new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });
                }

                var pTitle = new Paragraph(headerName, FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14f));
                var pInfo = new Paragraph(
                    (address1 ?? "") + (string.IsNullOrEmpty(address2) ? "" : "\n" + address2) +
                    (string.IsNullOrEmpty(phone) ? "" : "\n" + phone) +
                    (string.IsNullOrEmpty(taxNo) ? "" : "\nTax#: " + taxNo),
                    FontFactory.GetFont(FontFactory.HELVETICA, 9f));
                var cellInfo = new PdfPCell() { Border = Rectangle.NO_BORDER };
                cellInfo.AddElement(pTitle);
                cellInfo.AddElement(pInfo);
                hdr.AddCell(cellInfo);
                doc.Add(hdr);

                doc.Add(new Paragraph("Sales by Product", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12f)) { SpacingBefore = 8f, SpacingAfter = 2f });

                // Filters summary
                var fsb = new StringBuilder();
                fsb.Append("Date (UTC): ").Append(txtFrom.Text).Append(" to ").Append(txtTo.Text);
                if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) fsb.Append(" | Shop: ").Append(ddlShop.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlCategory.SelectedValue)) fsb.Append(" | Category: ").Append(ddlCategory.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlProduct.SelectedValue)) fsb.Append(" | Product: ").Append(ddlProduct.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlCashier.SelectedValue)) fsb.Append(" | Cashier: ").Append(ddlCashier.SelectedItem.Text);
                doc.Add(new Paragraph(fsb.ToString(), FontFactory.GetFont(FontFactory.HELVETICA, 9f)) { SpacingAfter = 6f });

                // Table
                var table = new PdfPTable(8) { WidthPercentage = 100f };
                table.SetWidths(new float[] { 2.0f, 1.3f, 1.6f, 0.8f, 1.0f, 1.0f, 1.0f, 1.0f });
                AddHeader(table, "Product");
                AddHeader(table, "Variant");
                AddHeader(table, "Category");
                AddHeader(table, "Qty", true);
                AddHeader(table, "Subtotal", true);
                AddHeader(table, "Discounts", true);
                AddHeader(table, "Tax", true);
                AddHeader(table, "Total", true);

                decimal tQty = 0m, tSub = 0m, tDis = 0m, tTax = 0m, tTot = 0m;

                foreach (DataRow r in dt.Rows)
                {
                    AddCell(table, SafeStr(r["ProductName"], ""));
                    AddCell(table, SafeStr(r["VariantSku"], ""));
                    AddCell(table, SafeStr(r["CategoryName"], ""));
                    var qty = SafeDec(r["Qty"]); tQty += qty; AddCellNum(table, qty);
                    var sub = SafeDec(r["Subtotal"]); tSub += sub; AddCellNum(table, sub);
                    var dis = SafeDec(r["DiscountTotal"]); tDis += dis; AddCellNum(table, dis);
                    var tax = SafeDec(r["TaxTotal"]); tTax += tax; AddCellNum(table, tax);
                    var tot = SafeDec(r["Total"]); tTot += tot; AddCellNum(table, tot);
                }

                // totals row
                var totLbl = new PdfPCell(new Phrase("Totals", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f)))
                {
                    Colspan = 3,
                    HorizontalAlignment = Element.ALIGN_RIGHT,
                    BackgroundColor = BaseColor.LIGHT_GRAY
                };
                table.AddCell(totLbl);
                AddCellNum(table, tQty, true);
                AddCellNum(table, tSub, true);
                AddCellNum(table, tDis, true);
                AddCellNum(table, tTax, true);
                AddCellNum(table, tTot, true);

                doc.Add(table);
                doc.Add(new Paragraph("Generated at (UTC): " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm"),
                    FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, 8f))
                { SpacingBefore = 6f });

                doc.Close();

                var bytes = ms.ToArray();
                Response.Clear();
                Response.Buffer = true;
                Response.ContentType = "application/pdf";
                var disp = openInline ? "inline" : "attachment";
                Response.AddHeader("Content-Disposition", disp + "; filename=SalesByProduct.pdf");
                Response.Cache.SetCacheability(HttpCacheability.NoCache);
                Response.BinaryWrite(bytes);
                Response.Flush();
                HttpContext.Current.ApplicationInstance.CompleteRequest();
            }
        }

        /* ==============
           === Helpers ===
           ============== */

        private static string SafeStr(object o, string defVal)
        {
            return (o == null || o == DBNull.Value) ? defVal : Convert.ToString(o);
        }

        private static decimal SafeDec(object o)
        {
            return (o == null || o == DBNull.Value) ? 0m : Convert.ToDecimal(o);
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
