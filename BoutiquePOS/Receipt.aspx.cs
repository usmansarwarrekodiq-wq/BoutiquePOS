using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Web.UI;
using BoutiquePOS.Data; // Db.GetConnection()

namespace BoutiquePOS.Web
{
    public partial class Receipt : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) RenderReceipt();
        }

        private static string SymbolFor(string code)
        {
            switch ((code ?? "").ToUpperInvariant())
            {
                case "PKR": return "₨";
                case "USD": return "$";
                case "EUR": return "€";
                case "GBP": return "£";
                case "AED": return "د.إ";
                case "SAR": return "ر.س";
                case "INR": return "₹";
                default: return "PKR";
            }
        }


        private void RenderReceipt()
        {
            if (!int.TryParse(Request.QueryString["sid"], out var saleId) || saleId <= 0)
            {
                LitHtml.Text = "<div style='color:red'>Invalid sale id.</div>";
                return;
            }

            try
            {
                int shopId = 0;
                string docNo = "";
                string currencyCode = "PKR";
                currencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "PKR" : currencyCode;
                decimal subtotal = 0, disc = 0, tax = 0, total = 0, paid = 0, balance = 0;
                DateTime? completedAt = null;

                using (var conn = Db.GetConnection())
                {
                    // 1) Sale header (+Shop currency)
                    using (var cmd = new SqlCommand(@"
                        SELECT s.ShopId, s.DocNo, s.Subtotal, s.DiscountTotal, s.TaxTotal, s.Total,
                               s.AmountPaid, s.BalanceDue, s.CompletedAtUtc,
                               sh.CurrencyCode, sh.TaxInclusive
                        FROM dbo.Sale s
                        JOIN dbo.Shop sh ON sh.ShopId = s.ShopId
                        WHERE s.SaleId=@sid;", conn))
                    {
                        cmd.Parameters.Add("@sid", SqlDbType.Int).Value = saleId;
                        using (var r = cmd.ExecuteReader())
                        {
                            if (!r.Read()) { LitHtml.Text = "<div style='color:red'>Sale not found.</div>"; return; }
                            shopId = (int)r["ShopId"];
                            docNo = Convert.ToString(r["DocNo"] ?? "");
                            subtotal = (decimal)r["Subtotal"];
                            disc = (decimal)r["DiscountTotal"];
                            tax = (decimal)r["TaxTotal"];
                            total = (decimal)r["Total"];
                            paid = (decimal)r["AmountPaid"];
                            balance = (decimal)r["BalanceDue"];
                            completedAt = r["CompletedAtUtc"] as DateTime?;
                            currencyCode = Convert.ToString(r["CurrencyCode"] ?? "USD");
                        }
                    }

                    // 2) Receipt config/template (+binary logo) and printer width
                    byte[] logo = null; string logoCtype = null;
                    string headerName = "Boutique";
                    string addr1 = null, addr2 = null, phone = null, taxReg = null, thanks = "Thank you!", footer = null;
                    string templateHtml = null;
                    int paperMm = 80, charsPerLine = 42;

                    using (var cmd = new SqlCommand("dbo.spReceipt_GetSetup", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId;

                        using (var rdr = cmd.ExecuteReader())
                        {
                            // Result 1: Printer config (width/chars)
                            if (rdr.Read())
                            {
                                if (HasCol(rdr, "PaperWidthMm") && !rdr.IsDBNull(rdr.GetOrdinal("PaperWidthMm")))
                                    paperMm = Convert.ToInt32(rdr["PaperWidthMm"]);
                                if (HasCol(rdr, "CharsPerLine") && !rdr.IsDBNull(rdr.GetOrdinal("CharsPerLine")))
                                    charsPerLine = Convert.ToInt32(rdr["CharsPerLine"]);
                            }

                            // Result 2: Template (+logo)
                            if (rdr.NextResult() && rdr.Read())
                            {
                                headerName = Convert.ToString(rdr["HeaderName"] ?? headerName);
                                addr1 = Convert.ToString(rdr["AddressLine1"] ?? "");
                                addr2 = Convert.ToString(rdr["AddressLine2"] ?? "");
                                phone = Convert.ToString(rdr["Phone"] ?? "");
                                taxReg = Convert.ToString(rdr["TaxRegNo"] ?? "");
                                thanks = Convert.ToString(rdr["ThanksText"] ?? thanks);
                                footer = Convert.ToString(rdr["FooterText"] ?? "");
                                templateHtml = Convert.ToString(rdr["TemplateHtml"] ?? "");

                                if (HasCol(rdr, "LogoImage") && !rdr.IsDBNull(rdr.GetOrdinal("LogoImage")))
                                {
                                    logo = (byte[])rdr["LogoImage"];
                                    logoCtype = Convert.ToString(rdr["LogoContentType"] ?? "image/png");
                                }
                            }
                        }
                    }

                    // Inject thermal CSS based on DB width
                    var cssWidth = $"{paperMm}mm";
                    LitCss.Text = $@"<style>
                        body {{ font-family: ui-monospace, Consolas, 'Courier New', monospace; font-size: 12px; margin: 0; }}
                        .center {{ text-align:center; }} .bold {{ font-weight:bold; }}
                        .line {{ border-top:1px dashed #777; margin:6px 0; }}
                        pre.itm {{ white-space: pre; margin:0; }}
                        @media print {{ @page {{ size: {cssWidth} auto; margin: 0; }} body {{ width: {cssWidth}; }} }}
                    </style>";

                    // 3) Load line items (NOTE: VariantSku, not Sku)
                    var dtLines = new DataTable();
                    using (var da = new SqlDataAdapter(@"
                        SELECT sl.Qty, sl.UnitPrice, sl.DiscountPct, sl.DiscountAmount, sl.TaxAmount, sl.LineTotal,
                               pv.VariantSku, pv.Barcode, ISNULL(p.Name,'') AS ProductName
                        FROM dbo.SaleLine sl
                        JOIN dbo.ProductVariant pv ON pv.VariantId = sl.VariantId
                        JOIN dbo.Product p ON p.ProductId = pv.ProductId
                        WHERE sl.SaleId=@sid
                        ORDER BY sl.SaleLineId;", conn))
                    {
                        da.SelectCommand.Parameters.Add("@sid", SqlDbType.Int).Value = saleId;
                        da.Fill(dtLines);
                    }

                    // 4) Payments
                    var dtPays = new DataTable();
                    using (var da = new SqlDataAdapter(@"
                        SELECT pm.Code, sp.Amount
                        FROM dbo.SalePayment sp
                        JOIN dbo.PaymentMethod pm ON pm.PaymentMethodId = sp.PaymentMethodId
                        WHERE sp.SaleId=@sid
                        ORDER BY sp.PaymentId;", conn))
                    {
                        da.SelectCommand.Parameters.Add("@sid", SqlDbType.Int).Value = saleId;
                        da.Fill(dtPays);
                    }

                    // 5) Compose HTML (thermal items as <pre>)
                    string sym = SymbolFor(currencyCode);

                    string LogoTag()
                    {
                        if (logo == null || logo.Length == 0) return "";
                        string b64 = Convert.ToBase64String(logo);
                        string ct = string.IsNullOrWhiteSpace(logoCtype) ? "image/png" : logoCtype;
                        return $"<div class='center'><img style='max-height:80px' src='data:{ct};base64,{b64}' /></div>";
                    }

                    // Column layout (based on charsPerLine)
                    int nameW = Math.Max(16, (int)Math.Floor(charsPerLine * 0.57));
                    int qtyW = 5;
                    int priceW = 7;
                    int totW = 8;
                    int gap = 1;
                    int ruleW = Math.Min(charsPerLine, nameW + qtyW + priceW + totW + (gap * 3));

                    string Trunc(string s, int len) => (s ?? "").Length <= len ? (s ?? "") : (s ?? "").Substring(0, Math.Max(0, len - 1)) + "…";
                    string PadR(string s, int w) => ((s ?? "") + new string(' ', w)).Substring(0, w);
                    string PadL(string s, int w) { s = (s ?? ""); return s.Length >= w ? s.Substring(s.Length - w, w) : new string(' ', w - s.Length) + s; }

                    var sbItems = new StringBuilder();
                    sbItems.Append("<pre class='itm'>");
                    sbItems.AppendLine(PadR("Item", nameW) + new string(' ', gap) +
                                       PadL("Qty", qtyW) + new string(' ', gap) +
                                       PadL("Price", priceW) + new string(' ', gap) +
                                       PadL("Total", totW));
                    sbItems.AppendLine(new string('-', ruleW));

                    foreach (DataRow row in dtLines.Rows)
                    {
                        string name = Convert.ToString(row["ProductName"]);
                        string sku = Convert.ToString(row["VariantSku"]);
                        decimal qty = (decimal)row["Qty"];
                        decimal price = (decimal)row["UnitPrice"];
                        decimal lineTotal = (decimal)row["LineTotal"];

                        string line1 = PadR(Trunc(name, nameW), nameW) + new string(' ', gap) +
                                       PadL(qty.ToString("0.##", CultureInfo.InvariantCulture), qtyW) + new string(' ', gap) +
                                       PadL(price.ToString("N2", CultureInfo.InvariantCulture), priceW) + new string(' ', gap) +
                                       PadL(lineTotal.ToString("N2", CultureInfo.InvariantCulture), totW);
                        sbItems.AppendLine(line1);

                        if (!string.IsNullOrWhiteSpace(sku))
                            sbItems.AppendLine(" " + Trunc(sku, Math.Min(nameW, charsPerLine - 1)));
                    }
                    sbItems.Append("</pre>");
                    string itemsBlock = sbItems.ToString();

                    // Payments section
                    var pays = new StringBuilder();
                    if (dtPays.Rows.Count > 0)
                    {
                        pays.Append("<div class='line'></div><div><strong>Payments</strong></div><pre class='itm'>");
                        foreach (DataRow row in dtPays.Rows)
                        {
                            string code = Convert.ToString(row["Code"]);
                            decimal amt = (decimal)row["Amount"];
                            string left = Trunc(code, charsPerLine - 12);
                            string right = $"{sym} {amt.ToString("N2", CultureInfo.InvariantCulture)}";
                            pays.AppendLine(PadR(left, charsPerLine - right.Length) + right);
                        }
                        pays.Append("</pre>");
                    }

                    string headerBlock = $@"
                        {LogoTag()}
                        <div class='center bold'>{Server.HtmlEncode(headerName)}</div>
                        {(string.IsNullOrWhiteSpace(addr1) ? "" : $"<div class='center'>{Server.HtmlEncode(addr1)}</div>")}
                        {(string.IsNullOrWhiteSpace(addr2) ? "" : $"<div class='center'>{Server.HtmlEncode(addr2)}</div>")}
                        {(string.IsNullOrWhiteSpace(phone) ? "" : $"<div class='center'>☎ {Server.HtmlEncode(phone)}</div>")}
                        {(string.IsNullOrWhiteSpace(taxReg) ? "" : $"<div class='center'>Tax Reg: {Server.HtmlEncode(taxReg)}</div>")}
                        <div class='line'></div>
                        <div>Doc: <strong>{Server.HtmlEncode(docNo)}</strong></div>
                        {(completedAt.HasValue ? $"<div>Date: {completedAt.Value:yyyy-MM-dd HH:mm}</div>" : "")}
                    ";

                    string totalsBlock = string.Format(CultureInfo.InvariantCulture, @"
                        <div class='line'></div>
                        <pre class='itm'>
{0}{1}
{2}{3}
{4}{5}
{6}{7}
{8}{9}
{10}{11}
                        </pre>",
                        PadR("Subtotal", charsPerLine - ($"{sym} {subtotal:N2}".Length)), $"{sym} {subtotal:N2}",
                        PadR("Discount", charsPerLine - ($"{sym} {disc:N2}".Length)), $"{sym} {disc:N2}",
                        PadR("Tax", charsPerLine - ($"{sym} {tax:N2}".Length)), $"{sym} {tax:N2}",
                        PadR("Total", charsPerLine - ($"{sym} {total:N2}".Length)), $"{sym} {total:N2}",
                        PadR("Paid", charsPerLine - ($"{sym} {paid:N2}".Length)), $"{sym} {paid:N2}",
                        PadR("Balance", charsPerLine - ($"{sym} {balance:N2}".Length)), $"{sym} {balance:N2}"
                    );

                    string footerBlock = $@"
                        <div class='line'></div>
                        {(string.IsNullOrWhiteSpace(thanks) ? "" : $"<div class='center'>{Server.HtmlEncode(thanks)}</div>")}
                        {(string.IsNullOrWhiteSpace(footer) ? "" : $"<div class='center'>{Server.HtmlEncode(footer)}</div>")}
                    ";

                    // Template tokens
                    string html;
                    if (!string.IsNullOrWhiteSpace(templateHtml))
                    {
                        html = templateHtml;
                        html = html.Replace("{{HEADER}}", headerBlock)
                                   .Replace("{{ITEMS}}", itemsBlock)
                                   .Replace("{{TOTALS}}", totalsBlock)
                                   .Replace("{{PAYMENTS}}", pays.ToString())
                                   .Replace("{{FOOTER}}", footerBlock);
                    }
                    else
                    {
                        html = $@"
                           <div>{headerBlock}</div>
                           <div>{itemsBlock}</div>
                           <div>{totalsBlock}</div>
                           <div>{pays}</div>
                           <div>{footerBlock}</div>";
                    }

                    LitHtml.Text = html;
                }
            }
            catch (Exception ex)
            {
                LitHtml.Text = "<div style='color:red'>Receipt failed: " + Server.HtmlEncode(ex.Message) + "</div>";
            }
        }

        private static bool HasCol(IDataRecord r, string name)
        {
            for (int i = 0; i < r.FieldCount; i++) if (r.GetName(i).Equals(name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
