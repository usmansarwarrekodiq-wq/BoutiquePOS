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
    public partial class ReturnsAnalysisReport : System.Web.UI.Page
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
                BindSuppliers();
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

        protected void ddlShop_SelectedIndexChanged(object sender, EventArgs e)
        {
            // If returns are shop-scoped to specific customers/suppliers, rebind as needed.
        }

        /* ========== Events ========== */

        protected void btnApply_Click(object sender, EventArgs e)
        {
            gvCust.PageIndex = 0;
            gvSupp.PageIndex = 0;
            BindGrids();
            Toast("Filters applied.");
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            ddlShop.SelectedIndex = 0;
            ddlCustomer.SelectedIndex = 0;
            ddlSupplier.SelectedIndex = 0;
            txtSearch.Text = string.Empty;
            SetDefaultDates();
            gvCust.PageIndex = 0;
            gvSupp.PageIndex = 0;
            BindGrids();
            Toast("Filters cleared.");
        }

        protected void gvCust_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvCust.PageIndex = e.NewPageIndex;
            BindCustomerReturns();
        }

        protected void gvSupp_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvSupp.PageIndex = e.NewPageIndex;
            BindSupplierReturns();
        }

        protected void gv_DataBound(object sender, EventArgs e)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "reinit", "initMaterialize();", true);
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
            BindCustomerReturns();
            BindSupplierReturns();
        }

        /* ===== A) Customer Returns ===== */

        private string BuildCustomerReturnsSql()
        {
            var sb = new StringBuilder();
            sb.AppendLine(@"
SELECT 
    r.SaleId                          AS CustomerReturnId,      -- keep existing grid column name
    r.DocNo                           AS ReturnNumber,          -- show the return document #
    r.CreatedAtUtc,                                             
    s.Name                            AS ShopName,
    (ISNULL(c.FirstName,'') 
      + CASE WHEN c.LastName IS NULL OR c.LastName='' THEN '' ELSE ' ' + c.LastName END) AS CustomerName,
    r.Total                           AS TotalAmount,
    r.Notes                           AS Note,
    os.SaleId                         AS OriginalSaleId,
    os.DocNo                          AS OriginalSaleNumber
FROM dbo.Sale AS r
LEFT JOIN dbo.Shop     AS s  ON s.ShopId = r.ShopId
LEFT JOIN dbo.Customer AS c  ON c.CustomerId = r.CustomerId
LEFT JOIN dbo.Sale     AS os ON os.SaleId = r.ReturnForSaleId
WHERE r.[Type] = 'RETURN'
  AND r.CreatedAtUtc >= @FromUtc AND r.CreatedAtUtc < @ToUtcEnd");
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                sb.Append(" AND r.ShopId = @ShopId");
            if (!string.IsNullOrEmpty(ddlCustomer.SelectedValue))
                sb.Append(" AND r.CustomerId = @CustomerId");
            sb.AppendLine(" ORDER BY r.CreatedAtUtc DESC, r.SaleId DESC");
            return sb.ToString();
        }


        private void BindCustomerReturnsParams(SqlCommand cmd, DateTime fromUtc, DateTime toUtcEnd)
        {
            cmd.Parameters.Add("@FromUtc", SqlDbType.DateTime2).Value = fromUtc;
            cmd.Parameters.Add("@ToUtcEnd", SqlDbType.DateTime2).Value = toUtcEnd;
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(ddlShop.SelectedValue);
            if (!string.IsNullOrEmpty(ddlCustomer.SelectedValue))
                cmd.Parameters.Add("@CustomerId", SqlDbType.Int).Value = Convert.ToInt32(ddlCustomer.SelectedValue);
        }

        private void BindCustomerReturns()
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd)) Toast("Invalid dates; using defaults.");
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildCustomerReturnsSql(), con))
                {
                    BindCustomerReturnsParams(cmd, fromUtc, toUtcEnd);
                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);

                    // search: ReturnNumber or Note
                    var view = dt.DefaultView;
                    var q = (txtSearch.Text ?? string.Empty).Trim();
                    if (q.Length > 0)
                    {
                        q = q.Replace("'", "''");
                        view.RowFilter = string.Format("Convert(ReturnNumber, 'System.String') LIKE '%{0}%' OR Note LIKE '%{0}%'", q);
                    }

                    gvCust.DataSource = view;
                    gvCust.DataBind();
                }
            }
        }

        /* ===== B) Supplier Returns ===== */

        private string BuildSupplierReturnsSql()
        {
            var sb = new StringBuilder();
            sb.AppendLine(@"
SELECT
    sr.SupplierReturnId,
    sr.RmaNumber                         AS ReturnNumber,
    sr.CreatedAtUtc,
    s.Name                               AS ShopName,
    sup.Name                             AS SupplierName,
    COALESCE(SUM(l.Qty), 0)              AS TotalQty,          -- new, real field
    CAST(NULL AS decimal(18,2))          AS TotalAmount,       -- placeholder to match UI
    CAST(''   AS nvarchar(4000))         AS Note               -- placeholder to match UI
FROM dbo.SupplierReturn AS sr
LEFT JOIN dbo.SupplierReturnLine AS l ON l.SupplierReturnId = sr.SupplierReturnId
LEFT JOIN dbo.Shop  AS s   ON s.ShopId    = sr.ShopId
LEFT JOIN dbo.Supplier AS sup ON sup.SupplierId = sr.SupplierId
WHERE sr.CreatedAtUtc >= @FromUtc AND sr.CreatedAtUtc < @ToUtcEnd");
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) sb.Append(" AND sr.ShopId = @ShopId");
            if (!string.IsNullOrEmpty(ddlSupplier.SelectedValue)) sb.Append(" AND sr.SupplierId = @SupplierId");
            sb.AppendLine(@"
GROUP BY
    sr.SupplierReturnId, sr.RmaNumber, sr.CreatedAtUtc, s.Name, sup.Name
ORDER BY sr.CreatedAtUtc DESC, sr.SupplierReturnId DESC");
            return sb.ToString();
        }



        private void BindSupplierReturnsParams(SqlCommand cmd, DateTime fromUtc, DateTime toUtcEnd)
        {
            cmd.Parameters.Add("@FromUtc", SqlDbType.DateTime2).Value = fromUtc;
            cmd.Parameters.Add("@ToUtcEnd", SqlDbType.DateTime2).Value = toUtcEnd;
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(ddlShop.SelectedValue);
            if (!string.IsNullOrEmpty(ddlSupplier.SelectedValue))
                cmd.Parameters.Add("@SupplierId", SqlDbType.Int).Value = Convert.ToInt32(ddlSupplier.SelectedValue);
        }

        private void BindSupplierReturns()
        {
            DateTime fromUtc, toUtcEnd;
            if (!TryGetDateRangeUtc(out fromUtc, out toUtcEnd)) Toast("Invalid dates; using defaults.");
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildSupplierReturnsSql(), con))
                {
                    BindSupplierReturnsParams(cmd, fromUtc, toUtcEnd);
                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);

                    // search: ReturnNumber or Note
                    var view = dt.DefaultView;
                    var q = (txtSearch.Text ?? string.Empty).Trim();
                    if (q.Length > 0)
                    {
                        q = q.Replace("'", "''");
                        view.RowFilter = string.Format("Convert(ReturnNumber, 'System.String') LIKE '%{0}%' OR Note LIKE '%{0}%'", q);
                    }

                    gvSupp.DataSource = view;
                    gvSupp.DataBind();
                }
            }
        }

        /* ========== Exports ========== */

        protected void btnCsv_Click(object sender, EventArgs e)
        {
            DateTime fromUtc, toUtcEnd;
            TryGetDateRangeUtc(out fromUtc, out toUtcEnd);

            var dtCust = GetTable(BuildCustomerReturnsSql(), cmd => BindCustomerReturnsParams(cmd, fromUtc, toUtcEnd));
            var dtSupp = GetTable(BuildSupplierReturnsSql(), cmd => BindSupplierReturnsParams(cmd, fromUtc, toUtcEnd));

            Response.Clear();
            Response.Buffer = true;
            Response.ContentType = "text/csv";
            Response.AddHeader("Content-Disposition", "attachment; filename=ReturnsAnalysis.csv");
            Response.Cache.SetCacheability(HttpCacheability.NoCache);

            // UTF-8 BOM
            Response.OutputStream.WriteByte(0xEF);
            Response.OutputStream.WriteByte(0xBB);
            Response.OutputStream.WriteByte(0xBF);

            // Section A
            WriteCsvLine(Response, new object[] { "Customer Returns" });
            WriteCsvLine(Response, new object[] { "When (UTC)", "Return #", "Shop", "Customer", "Amount", "Note" });
            foreach (DataRow r in dtCust.Rows)
                WriteCsvLine(Response, new object[] {
                    r["CreatedAtUtc"], r["ReturnNumber"], r["ShopName"], r["CustomerName"], r["TotalAmount"], r["Note"]
                });
            Response.OutputStream.Write(Encoding.UTF8.GetBytes("\r\n"), 0, 2);

            // Section B
            WriteCsvLine(Response, new object[] { "Supplier Returns" });
            WriteCsvLine(Response, new object[] { "When (UTC)", "Return #", "Shop", "Supplier", "Amount", "Note" });
            foreach (DataRow r in dtSupp.Rows)
                WriteCsvLine(Response, new object[] {
                    r["CreatedAtUtc"], r["ReturnNumber"], r["ShopName"], r["SupplierName"], r["TotalAmount"], r["Note"]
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

            var dtCust = GetTable(BuildCustomerReturnsSql(), cmd => BindCustomerReturnsParams(cmd, fromUtc, toUtcEnd));
            var dtSupp = GetTable(BuildSupplierReturnsSql(), cmd => BindSupplierReturnsParams(cmd, fromUtc, toUtcEnd));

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
                var doc = new Document(PageSize.A4.Rotate(), 36f, 36f, 48f, 36f); // landscape for two tables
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
                doc.Add(new Paragraph("Returns Analysis", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12f)) { SpacingBefore = 8f, SpacingAfter = 2f });
                var fsb = new StringBuilder();
                fsb.Append("Date (UTC): ").Append(txtFrom.Text).Append(" to ").Append(txtTo.Text);
                if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) fsb.Append(" | Shop: ").Append(ddlShop.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlCustomer.SelectedValue)) fsb.Append(" | Customer: ").Append(ddlCustomer.SelectedItem.Text);
                if (!string.IsNullOrEmpty(ddlSupplier.SelectedValue)) fsb.Append(" | Supplier: ").Append(ddlSupplier.SelectedItem.Text);
                doc.Add(new Paragraph(fsb.ToString(), FontFactory.GetFont(FontFactory.HELVETICA, 9f)) { SpacingAfter = 6f });

                /* Section A: Customer Returns */
                doc.Add(new Paragraph("A) Customer Returns", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10f)) { SpacingAfter = 4f });
                var tA = new PdfPTable(6) { WidthPercentage = 100f };
                tA.SetWidths(new float[] { 1.3f, 1.1f, 1.2f, 1.6f, 1.0f, 2.0f });
                AddHeader(tA, "When (UTC)");
                AddHeader(tA, "Return #");
                AddHeader(tA, "Shop");
                AddHeader(tA, "Customer");
                AddHeader(tA, "Amount", true);
                AddHeader(tA, "Note");

                decimal totCust = 0m;
                foreach (DataRow r in dtCust.Rows)
                {
                    AddCell(tA, Convert.ToDateTime(r["CreatedAtUtc"]).ToString("yyyy-MM-dd HH:mm"));
                    AddCell(tA, SafeStr(r["ReturnNumber"], ""));
                    AddCell(tA, SafeStr(r["ShopName"], ""));
                    AddCell(tA, SafeStr(r["CustomerName"], ""));
                    var amt = SafeDec(r["TotalAmount"]); totCust += amt; AddCellNum(tA, amt);
                    AddCell(tA, SafeStr(r["Note"], ""));
                }
                var totCustLbl = new PdfPCell(new Phrase("Total (Customer Returns)", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f)))
                { Colspan = 4, HorizontalAlignment = Element.ALIGN_RIGHT, BackgroundColor = BaseColor.LIGHT_GRAY };
                tA.AddCell(totCustLbl); AddCellNum(tA, totCust, true); tA.AddCell(new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });
                doc.Add(tA);

                /* Section B: Supplier Returns */
                doc.Add(new Paragraph("B) Supplier Returns", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10f)) { SpacingBefore = 10f, SpacingAfter = 4f });
                var tB = new PdfPTable(6) { WidthPercentage = 100f };
                tB.SetWidths(new float[] { 1.3f, 1.1f, 1.2f, 1.6f, 1.0f, 2.0f });
                AddHeader(tB, "When (UTC)");
                AddHeader(tB, "Return #");
                AddHeader(tB, "Shop");
                AddHeader(tB, "Supplier");
                AddHeader(tB, "Amount", true);
                AddHeader(tB, "Note");

                decimal totSupp = 0m;
                foreach (DataRow r in dtSupp.Rows)
                {
                    AddCell(tB, Convert.ToDateTime(r["CreatedAtUtc"]).ToString("yyyy-MM-dd"));
                    AddCell(tB, SafeStr(r["ReturnNumber"], ""));
                    AddCell(tB, SafeStr(r["ShopName"], ""));
                    AddCell(tB, SafeStr(r["SupplierName"], ""));
                    var amt = SafeDec(r["TotalAmount"]); totSupp += amt; AddCellNum(tB, amt);
                    AddCell(tB, SafeStr(r["Note"], ""));
                }
                var totSuppLbl = new PdfPCell(new Phrase("Total (Supplier Returns)", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f)))
                { Colspan = 4, HorizontalAlignment = Element.ALIGN_RIGHT, BackgroundColor = BaseColor.LIGHT_GRAY };
                tB.AddCell(totSuppLbl); AddCellNum(tB, totSupp, true); tB.AddCell(new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });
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
                Response.AddHeader("Content-Disposition", disp + "; filename=ReturnsAnalysis.pdf");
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
