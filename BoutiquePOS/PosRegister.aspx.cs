using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;                 // <-- for ScriptManager.RegisterStartupScript
using System.Web.UI.WebControls;
using System.Web.Services;          // <-- for [WebMethod]
using System.Collections.Generic;   // <-- for List<>
using BoutiquePOS.Data;
using BoutiquePOS.Data.Repositories;

namespace BoutiquePOS.Web
{
    public partial class PosRegister : System.Web.UI.Page
    {
        private readonly SaleRepository _sales = new SaleRepository();
        private readonly RbacRepository _rbac = new RbacRepository();

        private int SaleId
        {
            get { return (int)(Session["SaleId"] ?? 0); }
            set { Session["SaleId"] = value; }
        }
        private void BindCustomersPts()
        {
            ddlCustPts.Items.Clear();
            ddlCustPts.Items.Add(new System.Web.UI.WebControls.ListItem("-- Select Customer --", ""));
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP 500 CustomerId,
       (FirstName + ' ' + LastName + 
        CASE WHEN Email IS NULL THEN '' ELSE ' (' + Email + ')' END) AS Display
FROM dbo.Customer
WHERE IsActive=1
ORDER BY FirstName, LastName;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        ddlCustPts.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(r["Display"]), Convert.ToString(r["CustomerId"])
                        ));
                    }
                }
            }
        }

        private void BindShopsPts()
        {
            ddlShopPts.Items.Clear();
            ddlShopPts.Items.Add(new System.Web.UI.WebControls.ListItem("-- Global --", ""));
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT ShopId, Name FROM dbo.Shop WHERE IsActive=1 ORDER BY Name;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        ddlShopPts.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(r["Name"]), Convert.ToString(r["ShopId"])
                        ));
                    }
                }
            }
        }

        protected void btnCheckPts_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(ddlCustPts.SelectedValue))
            {
                lblPtsResult.Text = "Please select a customer.";
                return;
            }
            int customerId = Convert.ToInt32(ddlCustPts.SelectedValue);

            int? shopId = null;
            if (!string.IsNullOrEmpty(ddlShopPts.SelectedValue))
                shopId = Convert.ToInt32(ddlShopPts.SelectedValue);

            decimal? pts = PointsHelper.GetCustomerPoints(customerId, shopId);
            if (pts.HasValue)
                lblPtsResult.Text = "Points Balance: " + pts.Value.ToString("0.####");
            else
                lblPtsResult.Text = "No loyalty account found (for this shop/global).";

            // Re-init Materialize labels/selects after async postback if inside UpdatePanel
            MInit();
        }

        private void MInit()
        {
            string js = @"
try{
  if(window.M && M.updateTextFields){ M.updateTextFields(); }
  if(window.M && M.FormSelect){
    var elems = document.querySelectorAll('select');
    M.FormSelect.init(elems);
  }
}catch(_){ }";
            ScriptManager.RegisterStartupScript(this, GetType(), "mInitPts" + DateTime.UtcNow.Ticks, js, true);
        }
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                try
                {
                    int shopId = ParseInt(TxtShopId.Text, 1);
                    int userId = ParseInt(TxtUserId.Text, 1);
                    _rbac.AssertPermission(userId, shopId, "POS.Sale.Create");
                }
                catch (Exception ex)
                {
                    DisableAll(ex.Message);
                    return;
                }

                EnsureOpenSale();
                BindCartAndTotals();
                BindHeldBar();
                LblShopName.Text = "Shop: " + ParseInt(TxtShopId.Text, 1);
                ShowItemsView();
                UpMain.Update();
                BindShopsPts();
                BindCustomersPts();
            }
        }

        private void DisableAll(string message)
        {
            BtnAdd.Enabled = BtnClear.Enabled = BtnApplyCoupon.Enabled = BtnHold.Enabled = BtnResume.Enabled = BtnProceed.Enabled = false;
            BtnFinalize.Enabled = false;
            LblInfo.Text = "Permission denied: " + message;
            P_Info.Text = LblInfo.Text;
        }

        private void EnsureOpenSale()
        {
            if (SaleId > 0) return;

            int shopId = ParseInt(TxtShopId.Text, 1);
            int regId = ParseInt(TxtRegisterId.Text, 1);
            int userId = ParseInt(TxtUserId.Text, 1);
            int? customerId = string.IsNullOrWhiteSpace(TxtCustomerId.Text) ? (int?)null : ParseInt(TxtCustomerId.Text, 0);

            var (saleId, docNo) = _sales.CreateSale(shopId, regId, userId, customerId, "SALE");
            SaleId = saleId;
            LblInfo.Text = $"New sale started: {docNo}";
        }

        // ===== Autocomplete WebMethod =====
        public class SearchItem
        {
            public string Label { get; set; }
            public int VariantId { get; set; }
        }
        // --- STOCK HELPERS ---
        private decimal GetOnHand(int shopId, int variantId)
        {
            using (var conn = Db.GetConnection())
            using (var cmd = new SqlCommand(
                "SELECT ISNULL(OnHand,0) FROM dbo.Stock WHERE ShopId=@s AND VariantId=@v", conn))
            {
                cmd.Parameters.AddWithValue("@s", shopId);
                cmd.Parameters.AddWithValue("@v", variantId);
                var val = cmd.ExecuteScalar();
                return val == null ? 0m : Convert.ToDecimal(val);
            }
        }

        private decimal GetQtyInCurrentCart(int saleId, int variantId)
        {
            using (var conn = Db.GetConnection())
            using (var cmd = new SqlCommand(
                "SELECT ISNULL(SUM(Qty),0) FROM dbo.SaleLine WHERE SaleId=@sid AND VariantId=@v", conn))
            {
                cmd.Parameters.AddWithValue("@sid", saleId);
                cmd.Parameters.AddWithValue("@v", variantId);
                var val = cmd.ExecuteScalar();
                return val == null ? 0m : Convert.ToDecimal(val);
            }
        }

        // --- UI NOTIFY HELPERS ---
        private void Notify(string message)
        {
            // Label (server-rendered)
            LblInfo.Text = message;

            // Toast (client-side) with safe quote escaping
            string safe = (message ?? "").Replace("\\", "\\\\").Replace("'", "\\'");
            string js = $"try{{M&&M.toast&&M.toast({{html:'{safe}'}});}}catch(_{{}}){{}}";
            ScriptManager.RegisterStartupScript(this, GetType(), "toast" + DateTime.UtcNow.Ticks, js, true);
        }

        [WebMethod]
        public static List<SearchItem> SearchProducts(string q)
        {
            var list = new List<SearchItem>();
            if (string.IsNullOrWhiteSpace(q)) return list;

            using (var conn = Db.GetConnection())
            using (var cmd = new SqlCommand(@"
        ;WITH src AS (
            SELECT TOP 10
                v.VariantId,
                v.Barcode,
                v.VariantSku AS ProductCode,          -- <— here
                ISNULL(p.Name,'') AS ProductName
            FROM dbo.ProductVariant v
            LEFT JOIN dbo.Product p ON p.ProductId = v.ProductId
            WHERE v.IsActive = 1
              AND (
                    v.Barcode    LIKE @like OR
                    v.VariantSku LIKE @like OR          -- <— here
                    p.Name       LIKE @like OR
                    TRY_CONVERT(INT, @q) = v.VariantId
                  )
            ORDER BY
                CASE WHEN v.Barcode    = @q THEN 0 ELSE 1 END,
                CASE WHEN v.VariantSku = @q THEN 0 ELSE 1 END,   -- <— here
                CASE WHEN p.Name LIKE @like THEN 0 ELSE 1 END,
                v.VariantId
        )
        SELECT VariantId, Barcode, ProductCode, ProductName
        FROM src;", conn))
            {
                cmd.Parameters.AddWithValue("@q", q);
                cmd.Parameters.AddWithValue("@like", "%" + q + "%");
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        int variantId = (int)r["VariantId"];
                        string barcode = r["Barcode"] as string;
                        string code = r["ProductCode"] as string;
                        string name = r["ProductName"] as string;

                        string label = $"{(name ?? "Item")}"
                                     + $"{(string.IsNullOrWhiteSpace(code) ? "" : " (" + code + ")")}"
                                     + $"{(string.IsNullOrWhiteSpace(barcode) ? "" : " [" + barcode + "]")}"
                                     + $"   #{variantId}";

                        list.Add(new SearchItem { Label = label, VariantId = variantId });
                    }
                }
            }
            return list;
        }

        // ===== ITEMS VIEW =====
        protected void BtnClear_Click(object sender, EventArgs e)
        {
            Session.Remove("SaleId");
            EnsureOpenSale();
            BindCartAndTotals();
            BindHeldBar();
            ShowItemsView();
            UpMain.Update();
        }

        protected void BtnAdd_Click(object sender, EventArgs e)
        {
            try
            {
                int userId = ParseInt(TxtUserId.Text, 1);
                decimal qty = ParseDecimal(TxtQty.Text, 1m);

                int variantId = 0;
                if (!string.IsNullOrWhiteSpace(HfVariantId.Value) && int.TryParse(HfVariantId.Value, out var vid) && vid > 0)
                {
                    variantId = vid;
                }
                else
                {
                    string raw = (Request.Form["TxtSearch"] ?? "").Trim();
                    if (string.IsNullOrEmpty(raw))
                        throw new Exception("Type barcode/code/id/name to search.");
                    variantId = ResolveVariant(raw);   // your existing resolver
                }

                // === STOCK GUARD ===
                int shopIdForStock = ParseInt(TxtShopId.Text, 1);
                decimal onHand = GetOnHand(shopIdForStock, variantId);
                decimal inCart = GetQtyInCurrentCart(SaleId, variantId);
                decimal remaining = onHand - inCart;

                if (remaining <= 0m)
                {
                    Notify($"Out of stock. On hand: {onHand:0.##}. Cannot add this item.");
                    return;
                }

                if (qty > remaining)
                {
                    Notify($"Only {remaining:0.##} in stock. Reduce quantity to {remaining:0.##} or less.");
                    return;
                }
                // === END STOCK GUARD ===

                _sales.AddItem(SaleId, variantId, qty, null, 0, 0, null, userId);
                BindCartAndTotals();

                // Clear inputs
                HfVariantId.Value = "";
                TxtQty.Text = "1";

                // Inform remaining after add
                decimal newInCart = GetQtyInCurrentCart(SaleId, variantId);
                decimal newRemaining = Math.Max(0m, onHand - newInCart);
                Notify($"Added ✔  Stock remaining: {newRemaining:0.##}");
            }
            catch (Exception ex)
            {
                Notify("Add failed: " + ex.Message);
            }
        }

        protected void GridCart_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int index = Convert.ToInt32(e.CommandArgument);
            int saleLineId = Convert.ToInt32(GridCart.DataKeys[index].Value);

            try
            {
                if (e.CommandName == "del")
                {
                    using (var conn = Db.GetConnection())
                    using (var cmd = new SqlCommand(@"
                        DELETE FROM dbo.SaleLine WHERE SaleLineId=@lid AND SaleId=@sid;
                        EXEC dbo.spSale_RecalcTotals @SaleId=@sid;", conn))
                    {
                        cmd.Parameters.AddWithValue("@lid", saleLineId);
                        cmd.Parameters.AddWithValue("@sid", SaleId);
                        cmd.ExecuteNonQuery();
                    }
                }
                else if (e.CommandName == "upd")
                {
                    GridViewRow row = GridCart.Rows[index];
                    var txtPrice = (TextBox)row.FindControl("TxtUnitPrice");
                    var txtPct = (TextBox)row.FindControl("TxtDiscPct");
                    var txtAmt = (TextBox)row.FindControl("TxtDiscAmt");

                    decimal unitPrice = ParseDecimal(txtPrice.Text, 0m);
                    decimal discPct = ParseDecimal(txtPct.Text, 0m);
                    decimal discAmt = ParseDecimal(txtAmt.Text, 0m);

                    using (var conn = Db.GetConnection())
                    using (var cmd = new SqlCommand(@"
                        UPDATE sl
                           SET UnitPrice = @p,
                               DiscountPct = @dpct,
                               DiscountAmount = CASE WHEN @dpct > 0 THEN ROUND(@p*(@dpct/100.0),4) ELSE @damt END
                        FROM dbo.SaleLine sl
                        WHERE sl.SaleLineId=@lid AND sl.SaleId=@sid;

                        EXEC dbo.spSale_RecalcTotals @SaleId=@sid;", conn))
                    {
                        cmd.Parameters.AddWithValue("@sid", SaleId);
                        cmd.Parameters.AddWithValue("@lid", saleLineId);
                        cmd.Parameters.AddWithValue("@p", unitPrice);
                        cmd.Parameters.AddWithValue("@dpct", discPct);
                        cmd.Parameters.AddWithValue("@damt", discAmt);
                        cmd.ExecuteNonQuery();
                    }
                }

                BindCartAndTotals();
            }
            catch (Exception ex) { LblInfo.Text = "Update failed: " + ex.Message; }
        }

        protected void BtnApplyCoupon_Click(object sender, EventArgs e)
        {
            try
            {
                var code = (TxtCoupon.Text ?? "").Trim();
                if (string.IsNullOrEmpty(code)) { LblInfo.Text = "Enter a coupon code."; return; }

                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand(@"
                    DECLARE @Type NVARCHAR(30), @Min DECIMAL(18,4), @Pct DECIMAL(18,4), @Amt DECIMAL(18,4);
                    SELECT TOP 1 
                        @Type = Type,
                        @Min = ISNULL(MinSubtotal,0),
                        @Pct = CASE WHEN Type='PERCENT_OFF' THEN TRY_CONVERT(DECIMAL(18,4), JSON_VALUE(PayloadJson,'$.percent')) ELSE NULL END,
                        @Amt = CASE WHEN Type='AMOUNT_OFF'  THEN TRY_CONVERT(DECIMAL(18,4), JSON_VALUE(PayloadJson,'$.amount'))  ELSE NULL END
                    FROM dbo.Promotion
                    WHERE CouponCode = @code
                      AND IsActive = 1
                      AND (StartsAtUtc IS NULL OR StartsAtUtc <= SYSUTCDATETIME())
                      AND (EndsAtUtc   IS NULL OR EndsAtUtc   >= SYSUTCDATETIME());

                    IF @Type IS NULL 
                        THROW 51001, 'Invalid or expired coupon', 1;

                    DECLARE @sub DECIMAL(18,4) = (SELECT Subtotal FROM dbo.Sale WHERE SaleId=@sid);
                    IF @sub < @Min 
                        THROW 51002, 'Subtotal does not meet coupon minimum', 1;

                    UPDATE dbo.SaleLine SET DiscountAmount = 0, DiscountPct = 0 WHERE SaleId=@sid;

                    IF @Type='PERCENT_OFF' AND @Pct IS NOT NULL
                    BEGIN
                        UPDATE sl
                        SET DiscountPct=@Pct, DiscountAmount = ROUND(UnitPrice * (@Pct/100.0),4)
                        FROM dbo.SaleLine sl WHERE sl.SaleId=@sid;
                    END
                    ELSE IF @Type='AMOUNT_OFF' AND @Amt IS NOT NULL AND @Amt > 0
                    BEGIN
                        ;WITH base AS (
                          SELECT SaleLineId, (UnitPrice*Qty) AS BaseTotal
                          FROM dbo.SaleLine WHERE SaleId=@sid
                        ), sumx AS (
                          SELECT SUM(BaseTotal) AS SumBase FROM base
                        )
                        UPDATE sl
                        SET DiscountAmount = ROUND(b.BaseTotal / NULLIF(s.SumBase,0) * @Amt / NULLIF(sl.Qty,0),4)
                        FROM dbo.SaleLine sl
                        JOIN base b ON b.SaleLineId = sl.SaleLineId
                        CROSS JOIN sumx s
                        WHERE sl.SaleId=@sid;
                    END

                    EXEC dbo.spSale_RecalcTotals @SaleId=@sid;
                ", conn))
                {
                    cmd.Parameters.AddWithValue("@sid", SaleId);
                    cmd.Parameters.AddWithValue("@code", code);
                    cmd.ExecuteNonQuery();
                }

                BindCartAndTotals();
                LblInfo.Text = "Coupon applied.";
            }
            catch (SqlException x) when (x.Number == 51001 || x.Number == 51002)
            { LblInfo.Text = "Coupon error: " + x.Message; }
            catch (Exception ex)
            { LblInfo.Text = "Coupon failed: " + ex.Message; }
        }

        protected void BtnHold_Click(object sender, EventArgs e)
        {
            try
            {
                Session.Remove("SaleId");
                EnsureOpenSale();
                BindCartAndTotals();
                BindHeldBar();
                LblInfo.Text = "Sale held. New sale started.";
                UpMain.Update();
            }
            catch (Exception ex) { LblInfo.Text = "Hold failed: " + ex.Message; }
        }

        protected void BtnResume_Click(object sender, EventArgs e)
        {
            ResumeByDocNo((TxtResumeDoc.Text ?? "").Trim());
        }

        protected void Held_Command(object sender, CommandEventArgs e)
        {
            try
            {
                var doc = Convert.ToString(e.CommandArgument);
                if (string.IsNullOrWhiteSpace(doc)) return;

                if (e.CommandName == "resume")
                {
                    ResumeByDocNo(doc);
                    return;
                }

                if (e.CommandName == "cancel")
                {
                    using (var conn = Db.GetConnection())
                    using (var cmd = new SqlCommand(@"
                        UPDATE dbo.Sale 
                           SET Status='CANCELLED'
                         WHERE DocNo=@doc AND Status='OPEN' AND SaleId<>@sid;", conn))
                    {
                        cmd.Parameters.AddWithValue("@doc", doc);
                        cmd.Parameters.AddWithValue("@sid", SaleId);
                        int n = cmd.ExecuteNonQuery();
                        LblInfo.Text = n > 0 ? $"Held sale {doc} cancelled." : "Nothing to cancel.";
                    }
                    BindHeldBar();
                    UpMain.Update();
                }
            }
            catch (Exception ex)
            {
                LblInfo.Text = "Held action failed: " + ex.Message;
            }
        }

        private void ResumeByDocNo(string doc)
        {
            try
            {
                if (string.IsNullOrEmpty(doc)) { LblInfo.Text = "Enter/select a DocNo to resume."; return; }

                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand("SELECT SaleId FROM dbo.Sale WHERE DocNo=@doc AND Status='OPEN'", conn))
                {
                    cmd.Parameters.AddWithValue("@doc", doc);
                    var id = cmd.ExecuteScalar();
                    if (id == null) { LblInfo.Text = "Open sale not found for DocNo."; return; }
                    SaleId = Convert.ToInt32(id);
                }
                BindCartAndTotals();
                BindHeldBar();
                LblInfo.Text = "Sale resumed: " + doc;
                UpMain.Update();
            }
            catch (Exception ex) { LblInfo.Text = "Resume failed: " + ex.Message; }
        }

        protected void BtnProceed_Click(object sender, EventArgs e)
        {
            BindPaymentSummary();
            ShowPayView();
            UpMain.Update();   // render Pay view so client JS can open cash modal
        }

        // ===== PAYMENT VIEW (no partials) =====
        protected void BtnBackToItems_Click(object sender, EventArgs e)
        {
            ShowItemsView();
            UpMain.Update();
        }

        protected void BtnFinalize_Click(object sender, EventArgs e)
        {
            try
            {
                int userId = ParseInt(TxtUserId.Text, 1);

                // Gift card first (optional)
                decimal gcAmt = ParseDecimalOrZero(TxtGiftAmount.Text);
                string gcCode = string.IsNullOrWhiteSpace(TxtGiftCode.Text) ? null : TxtGiftCode.Text.Trim();
                if (gcCode != null && gcAmt > 0)
                {
                    _sales.AddPayment(SaleId, "GIFT_CARD", gcAmt, null, gcCode, userId);
                }

                // Current balance
                decimal balanceDue;
                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand("SELECT BalanceDue FROM dbo.Sale WHERE SaleId=@sid", conn))
                {
                    cmd.Parameters.AddWithValue("@sid", SaleId);
                    balanceDue = Convert.ToDecimal(cmd.ExecuteScalar() ?? 0m);
                }

                // No partials
                decimal cashReceived = ParseDecimalOrZero(TxtCashReceived.Text);
                if (cashReceived < balanceDue)
                {
                    P_Info.Text = $"Cash received is less than balance (₨ {balanceDue:n2}). Partial payments are disabled.";
                    return;
                }

                // Apply exact cash to cover balance
                if (balanceDue > 0)
                {
                    _sales.AddPayment(SaleId, "CASH", balanceDue, null, null, userId);
                }

                // Change
                var change = Math.Max(0m, cashReceived - balanceDue);
                LblChangeDue.Text = change.ToString("n2");

                // Finalize
                _sales.FinalizeSale(SaleId, userId);

                // Optional: store a simple printable receipt row
                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand(@"
                    DECLARE @html NVARCHAR(MAX) =
                    N'<html><head><meta charset=""utf-8""></head><body>' +
                    N'<h3 style=""margin:0 0 8px 0"">Boutique POS</h3>' +
                    N'<div>Doc: ' + (SELECT DocNo FROM dbo.Sale WHERE SaleId=@sid) + N'</div>' +
                    N'<div>Total (PKR): ₨ ' + FORMAT((SELECT Total FROM dbo.Sale WHERE SaleId=@sid),'N2') + N'</div>' +
                    N'<div>Shukriya!</div>' +
                    N'</body></html>';
                    INSERT INTO dbo.Receipt (SaleId, Channel, PayloadFormat, Payload, SentTo)
                    VALUES (@sid, 'PRINT', 'HTML', @html, NULL);
                ", conn))
                {
                    cmd.Parameters.AddWithValue("@sid", SaleId);
                    cmd.ExecuteNonQuery();
                }

                // Show toast and open receipt to print
                int completedSaleId = SaleId;
                string docNo = "";
                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand("SELECT DocNo FROM dbo.Sale WHERE SaleId=@sid", conn))
                {
                    cmd.Parameters.AddWithValue("@sid", completedSaleId);
                    docNo = Convert.ToString(cmd.ExecuteScalar() ?? "");
                }

                string js = $@"
  (function(){{
    M.toast({{html:'Sale {docNo} completed. Printing…', displayLength: 2000}});
    var url = 'Receipt.aspx?sid={completedSaleId}&print=1&return=PosRegister.aspx';
    // Try popup (best UX for cashier)
    var w = window.open(url, 'receiptWin', 'popup=true');
    if (w && !w.closed) {{
      try {{ w.focus(); }} catch(_){{
        // ignore
      }}
    }} else {{
      // Fallback for fullscreen/popup-blocked: navigate same tab
      window.location.href = url;
    }}
  }})();";
                ScriptManager.RegisterStartupScript(this, GetType(), "saleDonePrint", js, true);


                P_Info.Text = "Sale completed ✔ Receipt saved. Change due: ₨ " + change.ToString("n2");

                // Reset for next sale
                Session.Remove("SaleId");
                EnsureOpenSale();
                BindCartAndTotals();
                BindHeldBar();
                ShowItemsView();
                UpMain.Update();
            }
            catch (Exception ex) { P_Info.Text = "Complete failed: " + ex.Message; }
        }

        // ===== bind helpers =====
        private void BindCartAndTotals()
        {
            using (var conn = Db.GetConnection())
            {
                using (var da = new System.Data.SqlClient.SqlDataAdapter(
                    "SELECT SaleLineId, VariantId, Qty, UnitPrice, DiscountPct, DiscountAmount, TaxAmount, LineTotal FROM dbo.SaleLine WHERE SaleId=@sid ORDER BY SaleLineId",
                    conn))
                {
                    da.SelectCommand.Parameters.AddWithValue("@sid", SaleId);
                    var table = new DataTable();
                    da.Fill(table);
                    GridCart.DataSource = table;
                    GridCart.DataBind();
                }

                using (var cmd = new SqlCommand("SELECT Subtotal, DiscountTotal, TaxTotal, Total FROM dbo.Sale WHERE SaleId=@sid", conn))
                {
                    cmd.Parameters.AddWithValue("@sid", SaleId);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            LblSubtotal.Text = ((decimal)r["Subtotal"]).ToString("n2");
                            LblDiscount.Text = ((decimal)r["DiscountTotal"]).ToString("n2");
                            LblTax.Text = ((decimal)r["TaxTotal"]).ToString("n2");
                            LblTotal.Text = ((decimal)r["Total"]).ToString("n2");
                        }
                    }
                }
            }
        }

        private void BindPaymentSummary()
        {
            using (var conn = Db.GetConnection())
            {
                using (var da = new System.Data.SqlClient.SqlDataAdapter(
                    "SELECT VariantId, Qty, LineTotal FROM dbo.SaleLine WHERE SaleId=@sid ORDER BY SaleLineId",
                    conn))
                {
                    da.SelectCommand.Parameters.AddWithValue("@sid", SaleId);
                    var table = new DataTable();
                    da.Fill(table);
                    GridSummary.DataSource = table;
                    GridSummary.DataBind();
                }

                using (var cmd = new SqlCommand("SELECT Subtotal, DiscountTotal, TaxTotal, Total, AmountPaid, BalanceDue FROM dbo.Sale WHERE SaleId=@sid", conn))
                {
                    cmd.Parameters.AddWithValue("@sid", SaleId);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            P_Subtotal.Text = ((decimal)r["Subtotal"]).ToString("n2");
                            P_Discount.Text = ((decimal)r["DiscountTotal"]).ToString("n2");
                            P_Tax.Text = ((decimal)r["TaxTotal"]).ToString("n2");
                            P_Total.Text = ((decimal)r["Total"]).ToString("n2");
                            P_Paid.Text = ((decimal)r["AmountPaid"]).ToString("n2");
                            P_Balance.Text = ((decimal)r["BalanceDue"]).ToString("n2");
                        }
                    }
                }
            }
        }

        private void BindHeldBar()
        {
            using (var conn = Db.GetConnection())
            using (var da = new System.Data.SqlClient.SqlDataAdapter(
                "SELECT TOP 20 DocNo FROM dbo.Sale WHERE Status='OPEN' AND SaleId<>@sid ORDER BY SaleId DESC", conn))
            {
                da.SelectCommand.Parameters.AddWithValue("@sid", SaleId);
                var table = new DataTable();
                da.Fill(table);

                RptHeld.DataSource = table; RptHeld.DataBind();
                RptHeld2.DataSource = table; RptHeld2.DataBind();

                bool any = table.Rows.Count > 0;
                LblHeldEmpty.Text = any ? "" : "No held sales.";
                LblHeldEmpty2.Text = any ? "" : "No held sales.";
            }
        }

        private void ShowItemsView() { Mv.ActiveViewIndex = 0; }
        private void ShowPayView() { Mv.ActiveViewIndex = 1; }

        private int ResolveVariant(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) throw new Exception("Empty search.");
            if (int.TryParse(input, out var variantIdFromId))
                return variantIdFromId;

            using (var conn = Db.GetConnection())
            {
                // try barcode exact
                using (var cmd = new SqlCommand("SELECT VariantId FROM dbo.ProductVariant WHERE Barcode=@b AND IsActive=1", conn))
                {
                    cmd.Parameters.AddWithValue("@b", input);
                    var v = cmd.ExecuteScalar();
                    if (v != null) return Convert.ToInt32(v);
                }
                // try VariantSku exact
                // try VariantSku exact (was Sku)
                using (var cmd = new SqlCommand(
                    "SELECT TOP 1 VariantId FROM dbo.ProductVariant WHERE VariantSku=@c AND IsActive=1 ORDER BY VariantId", conn))
                {
                    cmd.Parameters.AddWithValue("@c", input);
                    var v = cmd.ExecuteScalar();
                    if (v != null) return Convert.ToInt32(v);
                }

                // try name contains
                using (var cmd = new SqlCommand(@"
            SELECT TOP 1 v.VariantId
            FROM dbo.ProductVariant v
            JOIN dbo.Product p ON p.ProductId=v.ProductId
            WHERE v.IsActive=1 AND p.Name LIKE @like
            ORDER BY v.VariantId;", conn))
                {
                    cmd.Parameters.AddWithValue("@like", "%" + input + "%");
                    var v = cmd.ExecuteScalar();
                    if (v != null) return Convert.ToInt32(v);
                }
            }
            throw new Exception("Item not found for given text.");
        }



        private static int ParseInt(string s, int fallback) => int.TryParse(s, out var v) ? v : fallback;
        private static decimal ParseDecimal(string s, decimal fallback) => decimal.TryParse(s, out var v) ? v : fallback;
        private static decimal ParseDecimalOrZero(string s) => string.IsNullOrWhiteSpace(s) ? 0m : ParseDecimal(s, 0m);
    }
}
