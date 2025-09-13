using System;
using System.Data.SqlClient;
using BoutiquePOS.Data;

namespace BoutiquePOS.Web
{
    public partial class ReceiptSettings : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) DdlPaper.SelectedValue = "58";
        }

        protected void BtnLoad_Click(object sender, EventArgs e)
        {
            try
            {
                int shopId = int.Parse(TxtShopId.Text);
                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand("dbo.spReceipt_GetConfig", conn))
                {
                    cmd.CommandType = System.Data.CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@ShopId", shopId);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            TxtPrinterName.Text = r["PrinterName"] as string;
                            DdlPaper.SelectedValue = Convert.ToString(r["PaperWidthMm"]);
                            TxtChars.Text = Convert.ToString(r["CharsPerLine"]);
                            TxtLogoUrl.Text = r["LogoUrl"] as string;
                            TxtHeader1.Text = r["HeaderLine1"] as string;
                            TxtHeader2.Text = r["HeaderLine2"] as string;
                            TxtAddress.Text = r["AddressLine"] as string;
                            TxtPhone.Text = r["PhoneLine"] as string;
                            TxtFooter1.Text = r["FooterLine1"] as string;
                            TxtFooter2.Text = r["FooterLine2"] as string;
                            TxtFooter3.Text = r["FooterLine3"] as string;
                            TxtCurrency.Text = Convert.ToString(r["CurrencySymbol"]);
                            LblMsg.Text = "Loaded.";
                        }
                        else
                        {
                            LblMsg.Text = "No settings yet for this shop.";
                        }
                    }
                }
            }
            catch (Exception ex) { LblMsg.Text = "Load failed: " + ex.Message; }
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            try
            {
                int shopId = int.Parse(TxtShopId.Text);
                int paper = int.Parse(DdlPaper.SelectedValue);
                int chars = int.Parse(TxtChars.Text);
                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand("dbo.spReceipt_SaveConfig", conn))
                {
                    cmd.CommandType = System.Data.CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@ShopId", shopId);
                    cmd.Parameters.AddWithValue("@PrinterName", (object)TxtPrinterName.Text ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@PaperWidthMm", paper);
                    cmd.Parameters.AddWithValue("@CharsPerLine", chars);
                    cmd.Parameters.AddWithValue("@LogoUrl", (object)TxtLogoUrl.Text ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@HeaderLine1", (object)TxtHeader1.Text ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@HeaderLine2", (object)TxtHeader2.Text ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@AddressLine", (object)TxtAddress.Text ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@PhoneLine", (object)TxtPhone.Text ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@FooterLine1", (object)TxtFooter1.Text ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@FooterLine2", (object)TxtFooter2.Text ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@FooterLine3", (object)TxtFooter3.Text ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@CurrencySymbol", (object)TxtCurrency.Text ?? "₨");
                    cmd.Parameters.AddWithValue("@UserId", 1);
                    cmd.ExecuteNonQuery();
                }
                LblMsg.Text = "Saved ✔";
            }
            catch (Exception ex) { LblMsg.Text = "Save failed: " + ex.Message; }
        }
    }
}
