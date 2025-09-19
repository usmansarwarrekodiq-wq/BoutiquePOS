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
    public partial class StockOnHandValuationReport : System.Web.UI.Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                SetDefaults();
                BindShops();
                BindCategories();
                BindProducts();
                BindGrid();
            }
        }

        private void SetDefaults()
        {
            txtLowStock.Text = "5";
        }

        private void BindShops()
        {
            ddlShop.Items.Clear();
            ddlShop.Items.Add(new System.Web.UI.WebControls.ListItem("(Any)", ""));
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand("SELECT ShopId, Name FROM dbo.Shop ORDER BY Name", con))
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

        protected void ddlShop_SelectedIndexChanged(object sender, EventArgs e)
        {
            // hook if later you want shop-specific product filtering
            BindGrid();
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
            txtLowStock.Text = "5";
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

        private decimal GetLowStockThreshold()
        {
            decimal n;
            if (!decimal.TryParse(txtLowStock.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out n) || n < 0) n = 5m;
            return n;
        }

        private string BuildSql()
        {
            // NOTE: Adjust Qty column name below if your Stock table uses a different name (e.g., Qty, OnHandQty).
            var sb = new StringBuilder();
            sb.AppendLine(@"
SELECT 
    sp.Name AS ShopName,
    p.Name AS ProductName,
    pv.VariantSku,
    st.OnHand,
    pv.CostPrice,
    pv.BasePrice,
    CAST(st.OnHand * pv.CostPrice AS DECIMAL(18,4)) AS ValuationCost,
    CAST(st.OnHand * pv.BasePrice AS DECIMAL(18,4)) AS ValuationRetail
FROM dbo.Stock st
JOIN dbo.Shop sp          ON sp.ShopId = st.ShopId
JOIN dbo.ProductVariant pv ON pv.VariantId = st.VariantId
JOIN dbo.Product p         ON p.ProductId = pv.ProductId
LEFT JOIN dbo.ProductCategory pc ON pc.ProductId = p.ProductId
LEFT JOIN dbo.Category c         ON c.CategoryId = pc.CategoryId
WHERE pv.IsActive = 1 AND p.IsActive = 1");
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) sb.Append(" AND st.ShopId=@ShopId");
            if (!string.IsNullOrEmpty(ddlCategory.SelectedValue)) sb.Append(" AND c.CategoryId=@CategoryId");
            if (!string.IsNullOrEmpty(ddlProduct.SelectedValue)) sb.Append(" AND p.ProductId=@ProductId");
            // Low stock threshold filter (optional visual only; we'll filter in SQL if provided)
            decimal thr = GetLowStockThreshold();
            if (thr >= 0) sb.Append(" AND st.OnHand <= @LowStockThreshold");

            sb.AppendLine(" ORDER BY sp.Name, p.Name, pv.VariantSku");
            return sb.ToString();
        }

        private void BindParams(SqlCommand cmd)
        {
            if (!string.IsNullOrEmpty(ddlShop.SelectedValue))
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = Convert.ToInt32(ddlShop.SelectedValue);
            if (!string.IsNullOrEmpty(ddlCategory.SelectedValue))
                cmd.Parameters.Add("@CategoryId", SqlDbType.Int).Value = Convert.ToInt32(ddlCategory.SelectedValue);
            if (!string.IsNullOrEmpty(ddlProduct.SelectedValue))
                cmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = Convert.ToInt32(ddlProduct.SelectedValue);

            cmd.Parameters.Add("@LowStockThreshold", SqlDbType.Decimal).Value = GetLowStockThreshold();
        }

        private void BindGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildSql(), con))
                {
                    BindParams(cmd);
                    DataTable dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);

                    // server-side search across Product/Variant/Shop
                    var view = dt.DefaultView;
                    var q = (txtSearch.Text ?? string.Empty).Trim();
                    if (q.Length > 0)
                    {
                        q = q.Replace("'", "''");
                        view.RowFilter =
                            string.Format("ProductName LIKE '%{0}%' OR VariantSku LIKE '%{0}%' OR ShopName LIKE '%{0}%'", q);
                    }

                    gv.DataSource = view;
                    gv.DataBind();
                }
            }
        }

        /* =========================
           ====== CSV Export =======
           ========================= */

        protected void btnCsv_Click(object sender, EventArgs e)
        {
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildSql(), con))
                {
                    BindParams(cmd);
                    using (var rd = cmd.ExecuteReader())
                    {
                        Response.Clear();
                        Response.Buffer = true;
                        Response.ContentType = "text/csv";
                        Response.AddHeader("Content-Disposition", "attachment; filename=StockOnHand.csv");
                        Response.Cache.SetCacheability(HttpCacheability.NoCache);

                        // UTF-8 BOM
                        Response.OutputStream.WriteByte(0xEF);
                        Response.OutputStream.WriteByte(0xBB);
                        Response.OutputStream.WriteByte(0xBF);

                        var cols = new[] { "ShopName", "ProductName", "VariantSku", "OnHand", "CostPrice", "BasePrice", "ValuationCost", "ValuationRetail" };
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

        /* =========================
           ======= PDF/Print =======
           ========================= */

        protected void btnPdf_Click(object sender, EventArgs e) { ExportPdf(false); }
        protected void btnPrint_Click(object sender, EventArgs e) { ExportPdf(true); }

        private void ExportPdf(bool openInline)
        {
            DataTable dt = new DataTable();
            using (SqlConnection con = Db.GetConnection())
            {
                Db.EnsureOpen(con);
                using (var cmd = new SqlCommand(BuildSql(), con))
                {
                    BindParams(cmd);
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

            using (var ms = new MemoryStream())
            {
                var doc = new Document(PageSize.A4.Rotate(), 36f, 36f, 48f, 36f); // landscape for wide table
                PdfWriter.GetInstance(doc, ms);
                doc.Open();

                // Header: logo + details
                var hdr = new PdfPTable(2) { WidthPercentage = 100f };
                hdr.SetWidths(new float[] { 1f, 3f });
                if (logoBytes != null && logoBytes.Length > 0)
                {
                    var img = Image.GetInstance(logoBytes);
                    img.ScaleToFit(80f, 80f);
                    hdr.AddCell(new PdfPCell(img) { Border = Rectangle.NO_BORDER });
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

                doc.Add(new Paragraph("Stock On Hand & Valuation", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12f)) { SpacingBefore = 8f, SpacingAfter = 2f });

                // Filters summary
                var fsb = new StringBuilder();
                if (!string.IsNullOrEmpty(ddlShop.SelectedValue)) fsb.Append("Shop: ").Append(ddlShop.SelectedItem.Text).Append("  ");
                if (!string.IsNullOrEmpty(ddlCategory.SelectedValue)) fsb.Append("Category: ").Append(ddlCategory.SelectedItem.Text).Append("  ");
                if (!string.IsNullOrEmpty(ddlProduct.SelectedValue)) fsb.Append("Product: ").Append(ddlProduct.SelectedItem.Text).Append("  ");
                fsb.Append("Low-stock ≤ ").Append(GetLowStockThreshold().ToString("N2"));
                doc.Add(new Paragraph(fsb.ToString(), FontFactory.GetFont(FontFactory.HELVETICA, 9f)) { SpacingAfter = 6f });

                // Table
                var table = new PdfPTable(8) { WidthPercentage = 100f };
                table.SetWidths(new float[] { 1.2f, 2.0f, 1.3f, 0.9f, 0.9f, 0.9f, 1.3f, 1.3f });
                AddHeader(table, "Shop");
                AddHeader(table, "Product");
                AddHeader(table, "Variant SKU");
                AddHeader(table, "On Hand", true);
                AddHeader(table, "Cost", true);
                AddHeader(table, "Retail", true);
                AddHeader(table, "Valuation (Cost)", true);
                AddHeader(table, "Valuation (Retail)", true);

                decimal tQty = 0m, tValCost = 0m, tValRetail = 0m;

                foreach (DataRow r in dt.Rows)
                {
                    AddCell(table, SafeStr(r["ShopName"], ""));
                    AddCell(table, SafeStr(r["ProductName"], ""));
                    AddCell(table, SafeStr(r["VariantSku"], ""));
                    var qty = SafeDec(r["OnHand"]); tQty += qty; AddCellNum(table, qty);
                    var cost = SafeDec(r["CostPrice"]); AddCellNum(table, cost);
                    var baseP = SafeDec(r["BasePrice"]); AddCellNum(table, baseP);
                    var vC = SafeDec(r["ValuationCost"]); tValCost += vC; AddCellNum(table, vC);
                    var vR = SafeDec(r["ValuationRetail"]); tValRetail += vR; AddCellNum(table, vR);
                }

                // totals row
                var totLbl = new PdfPCell(new Phrase("Totals", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f)))
                {
                    Colspan = 3,
                    HorizontalAlignment = Element.ALIGN_RIGHT,
                    BackgroundColor = BaseColor.LIGHT_GRAY
                };
                table.AddCell(totLbl);
                AddCellNum(table, tQty, true);               // On Hand total
                AddCell(table, "");                          // Cost blank
                AddCell(table, "");                          // Retail blank
                AddCellNum(table, tValCost, true);
                AddCellNum(table, tValRetail, true);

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
                Response.AddHeader("Content-Disposition", disp + "; filename=StockOnHand.pdf");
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
