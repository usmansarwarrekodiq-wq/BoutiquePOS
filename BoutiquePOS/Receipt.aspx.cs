using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using BoutiquePOS.Data;

namespace BoutiquePOS.Web
{
    public partial class Receipt : System.Web.UI.Page
    {
        protected int PaperWidthMm = 58; // default
        protected string Curr = "₨";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;
            int saleId = Convert.ToInt32(Request.QueryString["sid"]);
            if (saleId <= 0) { Response.Write("Missing sid"); Response.End(); return; }

            // Load sale, shop, lines, payments
            int shopId = 0, cashierId = 0;
            DateTime createdUtc = DateTime.UtcNow;
            string doc = "";
            decimal subtotal = 0, disc = 0, tax = 0, total = 0, paid = 0, change = 0;

            using (var conn = Db.GetConnection())
            {
                using (var cmd = new SqlCommand(@"
                    SELECT s.ShopId, s.CashierId, s.DocNo, s.CreatedAtUtc, s.Subtotal, s.DiscountTotal, s.TaxTotal, s.Total, s.AmountPaid
                    FROM dbo.Sale s WHERE s.SaleId=@sid;
                ", conn))
                {
                    cmd.Parameters.AddWithValue("@sid", saleId);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) { Response.Write("Sale not found"); Response.End(); return; }
                        shopId = r.GetInt32(0);
                        cashierId = r.IsDBNull(1) ? 0 : r.GetInt32(1);
                        doc = r["DocNo"].ToString();
                        createdUtc = (DateTime)r["CreatedAtUtc"];
                        subtotal = (decimal)r["Subtotal"];
                        disc = (decimal)r["DiscountTotal"];
                        tax = (decimal)r["TaxTotal"];
                        total = (decimal)r["Total"];
                        paid = (decimal)r["AmountPaid"];
                    }
                }

                // Load config
                using (var cmd = new SqlCommand("dbo.spReceipt_GetConfig", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@ShopId", shopId);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            PaperWidthMm = Convert.ToInt32(r["PaperWidthMm"]);
                            Curr = Convert.ToString(r["CurrencySymbol"] ?? "₨");

                            var logoUrl = r["LogoUrl"] as string;
                            if (!string.IsNullOrWhiteSpace(logoUrl)) { ImgLogo.Visible = true; ImgLogo.ImageUrl = logoUrl; }

                            LHeader1.Text = Server.HtmlEncode(r["HeaderLine1"] as string ?? "");
                            LHeader2.Text = Server.HtmlEncode(r["HeaderLine2"] as string ?? "");
                            LAddr.Text = Server.HtmlEncode(r["AddressLine"] as string ?? "");
                            LPhone.Text = Server.HtmlEncode(r["PhoneLine"] as string ?? "");
                            LFooter1.Text = Server.HtmlEncode(r["FooterLine1"] as string ?? "");
                            LFooter2.Text = Server.HtmlEncode(r["FooterLine2"] as string ?? "");
                            LFooter3.Text = Server.HtmlEncode(r["FooterLine3"] as string ?? "");
                        }
                    }
                }

                // Lines
                using (var da = new System.Data.SqlClient.SqlDataAdapter(@"
                    SELECT 
                        sl.Qty,
                        sl.UnitPrice,
                        (sl.DiscountAmount) AS Discount,   -- per unit discount
                        (sl.UnitPrice*sl.Qty - sl.DiscountAmount*sl.Qty) AS LineTotal,
                        ISNULL(p.Name,'Item') AS Name
                    FROM dbo.SaleLine sl
                    LEFT JOIN dbo.ProductVariant v ON v.VariantId = sl.VariantId
                    LEFT JOIN dbo.Product p ON p.ProductId = v.ProductId
                    WHERE sl.SaleId=@sid
                    ORDER BY sl.SaleLineId;", conn))
                {
                    da.SelectCommand.Parameters.AddWithValue("@sid", saleId);
                    var table = new DataTable();
                    da.Fill(table);

                    // Build formatted columns
                    table.Columns.Add("UnitPriceFmt", typeof(string));
                    table.Columns.Add("DiscountFmt", typeof(string));
                    table.Columns.Add("LineTotalFmt", typeof(string));
                    foreach (DataRow row in table.Rows)
                    {
                        var up = (decimal)row["UnitPrice"];
                        var d = (decimal)row["Discount"];
                        var lt = (decimal)row["LineTotal"];
                        row["UnitPriceFmt"] = Curr + " " + up.ToString("n2");
                        row["DiscountFmt"] = Curr + " " + (d * (decimal)row["Qty"]).ToString("n2");
                        row["LineTotalFmt"] = Curr + " " + lt.ToString("n2");
                    }
                    RptLines.DataSource = table;
                    RptLines.DataBind();
                }

                // Change = Paid - Total (if positive)
                change = Math.Max(0m, paid - total);
            }

            // Header info
            LDoc.Text = Server.HtmlEncode(doc);
            LDate.Text = createdUtc.ToLocalTime().ToString("dd-MMM-yyyy HH:mm");
            LCashier.Text = cashierId.ToString();

            // Totals
            LSub.Text = Curr + " " + subtotal.ToString("n2");
            LDisc.Text = Curr + " " + disc.ToString("n2");
            LTax.Text = Curr + " " + tax.ToString("n2");
            LTotal.Text = Curr + " " + total.ToString("n2");
            LPaid.Text = Curr + " " + paid.ToString("n2");
            LChange.Text = Curr + " " + change.ToString("n2");
        }
    }
}
