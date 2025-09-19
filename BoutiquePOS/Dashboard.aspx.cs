using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Web.UI;
using BoutiquePOS.Data; // Db.GetConnection(), Db.EnsureOpen(con)
using Newtonsoft.Json;

namespace BoutiquePOS.Web
{
    public partial class Dashboard : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                ApplyDefaultDates7d();
                BindShops();
                BindRegisters();
                DdAutoRefresh.SelectedValue = "0";
                BindAll();
            }
        }

        // ======== Date helpers (default last 7 days; server UTC) ========
        private void ApplyDefaultDates7d()
        {
            DateTime utcNow = DateTime.UtcNow.Date;
            DateTime from = utcNow.AddDays(-7);
            DateTime to = utcNow;
            TxtFrom.Text = from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            TxtTo.Text = to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
        private void ApplyToday()
        {
            DateTime d = DateTime.UtcNow.Date;
            TxtFrom.Text = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            TxtTo.Text = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
        private void ApplyLastDays(int days)
        {
            DateTime end = DateTime.UtcNow.Date;
            DateTime start = end.AddDays(-days);
            TxtFrom.Text = start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            TxtTo.Text = end.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
        private void ApplyYtd()
        {
            DateTime end = DateTime.UtcNow.Date;
            DateTime start = new DateTime(end.Year, 1, 1);
            TxtFrom.Text = start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            TxtTo.Text = end.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        // ======== Filters ========
        private void GetDateRange(out DateTime fromUtc, out DateTime toUtc)
        {
            DateTime f, t;
            if (!DateTime.TryParse(TxtFrom.Text, out f) || !DateTime.TryParse(TxtTo.Text, out t))
            {
                ApplyDefaultDates7d();
                DateTime.TryParse(TxtFrom.Text, out f);
                DateTime.TryParse(TxtTo.Text, out t);
            }
            fromUtc = DateTime.SpecifyKind(f.Date, DateTimeKind.Utc);
            toUtc = DateTime.SpecifyKind(t.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);
        }

        private int? GetShopIdOrNull()
        {
            int id;
            if (int.TryParse(DdShop.SelectedValue, out id) && id > 0)
                return id;
            return null;
        }

        private int? GetRegisterIdOrNull()
        {
            int id;
            if (int.TryParse(DdRegister.SelectedValue, out id) && id > 0)
                return id;
            return null;
        }

        private void AddCommon(SqlCommand cmd, int? shopId, int? regId, DateTime fromUtc, DateTime toUtc)
        {
            if (shopId.HasValue)
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId.Value;
            else
                cmd.Parameters.AddWithValue("@ShopId", DBNull.Value);

            if (regId.HasValue)
                cmd.Parameters.Add("@RegisterId", SqlDbType.Int).Value = regId.Value;
            else
                cmd.Parameters.AddWithValue("@RegisterId", DBNull.Value);

            cmd.Parameters.Add("@FromUtc", SqlDbType.DateTime2).Value = fromUtc;
            cmd.Parameters.Add("@ToUtc", SqlDbType.DateTime2).Value = toUtc;
        }

        // ======== Initial filter binding ========
        private void BindShops()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT ShopId, Name FROM dbo.Shop WHERE IsActive=1 ORDER BY Name", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    DdShop.Items.Clear();
                    DdShop.Items.Add(new System.Web.UI.WebControls.ListItem("(All Shops)", ""));
                    while (rd.Read())
                        DdShop.Items.Add(new System.Web.UI.WebControls.ListItem(Convert.ToString(rd["Name"]), Convert.ToString(rd["ShopId"])));
                }
            }
            if (DdShop.Items.Count > 0) DdShop.SelectedIndex = 0;
        }

        private void BindRegisters()
        {
            int? shopId = GetShopIdOrNull();
            DdRegister.Items.Clear();
            DdRegister.Items.Add(new System.Web.UI.WebControls.ListItem("(All Registers)", ""));
            if (!shopId.HasValue) return;

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT RegisterId, Name FROM dbo.Register WHERE ShopId=@ShopId AND IsActive=1 ORDER BY Name", con))
            {
                cmd.Parameters.Add("@ShopId", SqlDbType.Int).Value = shopId.Value;
                Db.EnsureOpen(con);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                        DdRegister.Items.Add(new System.Web.UI.WebControls.ListItem(Convert.ToString(rd["Name"]), Convert.ToString(rd["RegisterId"])));
                }
            }
        }

        // ======== All binds ========
        private void BindAll()
        {
            // Phase 1
            BindSalesTrend();
            BindKpisAndDeltas();
            BindProfitabilityKpis();
            BindPaymentMix();
            BindSalesByCategory();
            BindCashierLeaderboard();
            BindTopItems();
            BindTopCustomers();
            BindRecentReturns();

            // Phase 2
            BindBasketComposition();
            BindNetVsGross();
            BindReturnsTrend();

            // Phase 3
            BindSupplierKpis();
            BindSupplierPerformance();
            BindStockAging();
            BindLowStock();
            BindSupplierPerformanceGrid();
            BindCategoryContribution();

            // Phase 4
            BindRealtimeKpis();
            BindLiveSalesFeed();
            BindShiftActivity();
            BindHourlyLive();

            // Phase 5
            BindPredictedSalesAndItems();
            BindPredictiveTrend();
            BindPredictedCategory();
            BindClvDistribution();
            BindForecastReorder();

            LblLastUpdated.Text = "Last updated: " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture);
            ScriptManager.RegisterStartupScript(this, this.GetType(), Guid.NewGuid().ToString(), "rebuildCharts(); initMaterialize();", true);
        }

        // ===================== PHASE 1 =====================

        // Core KPIs & deltas (Gross, Discount, Tax, Orders, Units, AOV)
        private void BindKpisAndDeltas()
        {
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull();
            int? regId = GetRegisterIdOrNull();

            string kpiSql =
                "SELECT SUM(s.Total) AS Gross, SUM(s.DiscountTotal) AS Disc, SUM(s.TaxTotal) AS Tax, " +
                "COUNT(*) AS Orders, SUM(sl.Qty) AS Units " +
                "FROM dbo.Sale s " +
                "LEFT JOIN dbo.SaleLine sl ON sl.SaleId = s.SaleId " +
                "WHERE (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "AND s.Status IN ('COMPLETED','CLOSED') AND s.[Type] IN ('SALE','RETURN')";

            decimal gross = 0, disc = 0, tax = 0, units = 0; int orders = 0;

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(kpiSql, con))
            {
                AddCommon(cmd, shopId, regId, f, t);
                Db.EnsureOpen(con);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        gross = ToDec(rd["Gross"]);
                        disc = ToDec(rd["Disc"]);
                        tax = ToDec(rd["Tax"]);
                        orders = rd["Orders"] == DBNull.Value ? 0 : Convert.ToInt32(rd["Orders"]);
                        units = ToDec(rd["Units"]);
                    }
                }
            }

            decimal aov = orders > 0 ? gross / orders : 0m;

            KpiGross.Text = gross.ToString("N2");
            KpiDiscount.Text = disc.ToString("N2");
            KpiTax.Text = tax.ToString("N2");
            KpiOrders.Text = orders.ToString("N0");
            KpiUnits.Text = units.ToString("N0");
            KpiAov.Text = aov.ToString("N2");

            // Deltas vs previous period
            TimeSpan span = t - f;
            DateTime pf = f - span - TimeSpan.FromDays(1);
            DateTime pt = f - TimeSpan.FromTicks(1);

            decimal pg = 0, pd = 0, ptax = 0, punits = 0; int pord = 0;

            using (SqlConnection con2 = Db.GetConnection())
            using (SqlCommand cmd2 = new SqlCommand(kpiSql, con2))
            {
                AddCommon(cmd2, shopId, regId, pf, pt);
                Db.EnsureOpen(con2);
                using (SqlDataReader rd = cmd2.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        pg = ToDec(rd["Gross"]);
                        pd = ToDec(rd["Disc"]);
                        ptax = ToDec(rd["Tax"]);
                        pord = rd["Orders"] == DBNull.Value ? 0 : Convert.ToInt32(rd["Orders"]);
                        punits = ToDec(rd["Units"]);
                    }
                }
            }

            decimal paov = pord > 0 ? (pg / pord) : 0m;
            KpiGrossDelta.Text = Delta(pg, gross);
            KpiOrdersDelta.Text = Delta(pord, orders);
            KpiUnitsDelta.Text = Delta(punits, units);
            KpiAovDelta.Text = Delta(paov, aov);
            KpiDiscountDelta.Text = Delta(pd, disc);
            KpiTaxDelta.Text = Delta(ptax, tax);
        }

        // Profitability KPIs: Net Sales, Returns %, Margin %
        private void BindProfitabilityKpis()
        {
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull();
            int? regId = GetRegisterIdOrNull();

            string sql =
                "WITH LastCost AS ( " +
                "   SELECT VariantId, CostPrice, ROW_NUMBER() OVER (PARTITION BY VariantId ORDER BY PoLineId DESC) AS rn " +
                "   FROM dbo.PurchaseOrderLine " +
                ") " +
                "SELECT " +
                "   SUM(CASE WHEN s.[Type]='SALE' THEN s.Total ELSE 0 END) AS GrossSales, " +
                "   SUM(CASE WHEN s.[Type]='RETURN' THEN s.Total ELSE 0 END) AS Returns, " +
                "   SUM(s.Total - s.DiscountTotal) AS NetSales, " +
                "   SUM(sl.Qty * ISNULL(lc.CostPrice,0)) AS CostOfGoods " +
                "FROM dbo.Sale s " +
                "LEFT JOIN dbo.SaleLine sl ON sl.SaleId=s.SaleId " +
                "LEFT JOIN LastCost lc ON lc.VariantId=sl.VariantId AND lc.rn=1 " +
                "WHERE (@ShopId IS NULL OR s.ShopId=@ShopId) " +
                "AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "AND s.Status IN ('COMPLETED','CLOSED') " +
                "AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc";

            decimal gross = 0, net = 0, ret = 0, cost = 0;

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                AddCommon(cmd, shopId, regId, f, t);
                Db.EnsureOpen(con);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        gross = ToDec(rd["GrossSales"]);
                        net = ToDec(rd["NetSales"]);
                        ret = ToDec(rd["Returns"]);
                        cost = ToDec(rd["CostOfGoods"]);
                    }
                }
            }

            decimal marginPct = gross > 0 ? ((gross - cost) / gross) * 100m : 0m;
            decimal returnsPct = gross > 0 ? (ret / gross) * 100m : 0m;

            KpiNetSales.Text = net.ToString("N2");
            KpiReturnsPct.Text = returnsPct.ToString("N2") + "%";
            KpiMarginPct.Text = marginPct.ToString("N2") + "%";
        }

        // Sales Trend (line) — returns negative
        private void BindSalesTrend()
        {
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull();
            int? regId = GetRegisterIdOrNull();

            bool byHour = (t - f).TotalDays <= 2.0;
            string sql = byHour
                ? "SELECT CONVERT(varchar(13), s.CreatedAtUtc, 120) AS Bucket, " +
                  "SUM(CASE WHEN s.[Type] = 'SALE' THEN s.Total ELSE -s.Total END) AS Sales " +
                  "FROM dbo.Sale s " +
                  "WHERE (@ShopId IS NULL OR s.ShopId=@ShopId) " +
                  "AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                  "AND s.Status IN ('COMPLETED','CLOSED') AND s.[Type] IN ('SALE','RETURN') " +
                  "AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                  "GROUP BY CONVERT(varchar(13), s.CreatedAtUtc, 120) ORDER BY Bucket"
                : "SELECT CONVERT(date, s.CreatedAtUtc) AS Bucket, " +
                  "SUM(CASE WHEN s.[Type] = 'SALE' THEN s.Total ELSE -s.Total END) AS Sales " +
                  "FROM dbo.Sale s " +
                  "WHERE (@ShopId IS NULL OR s.ShopId=@ShopId) " +
                  "AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                  "AND s.Status IN ('COMPLETED','CLOSED') AND s.[Type] IN ('SALE','RETURN') " +
                  "AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                  "GROUP BY CONVERT(date, s.CreatedAtUtc) ORDER BY Bucket";

            DataTable dt = Query(sql, shopId, regId, f, t);

            string[] labels;
            double[] values;

            if (dt.Rows.Count == 0)
            {
                labels = new[] { DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) };
                values = new[] { 0.0 };
            }
            else
            {
                labels = new string[dt.Rows.Count];
                values = new double[dt.Rows.Count];
                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    labels[i] = Convert.ToString(dt.Rows[i]["Bucket"], CultureInfo.InvariantCulture);
                    values[i] = dt.Rows[i]["Sales"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["Sales"], CultureInfo.InvariantCulture);
                }
            }

            var payload = new
            {
                labels = labels,
                datasets = new object[]
                {
                    new { label = "Sales", data = values, fill = false, tension = 0.25 }
                }
            };
            HidSalesTrendJson.Value = JsonConvert.SerializeObject(payload);
        }

        // Payment Mix (donut)
        private void BindPaymentMix()
        {
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull();
            int? regId = GetRegisterIdOrNull();

            string sql =
                "SELECT pm.Name AS Method, SUM(sp.Amount) AS Amount " +
                "FROM dbo.SalePayment sp " +
                "JOIN dbo.Sale s ON s.SaleId = sp.SaleId " +
                "JOIN dbo.PaymentMethod pm ON pm.PaymentMethodId = sp.PaymentMethodId " +
                "WHERE (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "AND s.Status IN ('COMPLETED','CLOSED') AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "GROUP BY pm.Name ORDER BY SUM(sp.Amount) DESC";

            DataTable dt = Query(sql, shopId, regId, f, t);

            if (dt.Rows.Count == 0)
            {
                var emptyPayload = new { labels = new[] { "No Data" }, datasets = new object[] { new { label = "Amount", data = new[] { 0.0 } } } };
                HidPaymentMixJson.Value = JsonConvert.SerializeObject(emptyPayload);
                return;
            }

            string[] labels = new string[dt.Rows.Count];
            double[] values = new double[dt.Rows.Count];
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                labels[i] = Convert.ToString(dt.Rows[i]["Method"]);
                values[i] = dt.Rows[i]["Amount"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["Amount"]);
            }

            var payload = new { labels = labels, datasets = new object[] { new { label = "Amount", data = values } } };
            HidPaymentMixJson.Value = JsonConvert.SerializeObject(payload);
        }

        // Sales by Category (bar)
        private void BindSalesByCategory()
        {
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull();
            int? regId = GetRegisterIdOrNull();

            string sql =
                "SELECT TOP 12 ISNULL(c.Name,'(Uncategorized)') AS Category, SUM(sl.LineTotal) AS Sales " +
                "FROM dbo.SaleLine sl " +
                "JOIN dbo.Sale s ON s.SaleId=sl.SaleId " +
                "JOIN dbo.ProductVariant v ON v.VariantId=sl.VariantId " +
                "JOIN dbo.Product p ON p.ProductId=v.ProductId " +
                "LEFT JOIN dbo.ProductCategory pc ON pc.ProductId=p.ProductId " +
                "LEFT JOIN dbo.Category c ON c.CategoryId=pc.CategoryId " +
                "WHERE (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "AND s.Status IN ('COMPLETED','CLOSED') AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "GROUP BY ISNULL(c.Name,'(Uncategorized)') " +
                "ORDER BY SUM(sl.LineTotal) DESC";

            DataTable dt = Query(sql, shopId, regId, f, t);

            if (dt.Rows.Count == 0)
            {
                var emptyPayload = new { labels = new[] { "(No Sales)" }, datasets = new object[] { new { label = "Sales", data = new[] { 0.0 } } } };
                HidSalesByCategoryJson.Value = JsonConvert.SerializeObject(emptyPayload);
                return;
            }

            string[] labels = new string[dt.Rows.Count];
            double[] values = new double[dt.Rows.Count];
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                labels[i] = Convert.ToString(dt.Rows[i]["Category"]);
                values[i] = dt.Rows[i]["Sales"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["Sales"]);
            }

            var payload = new { labels = labels, datasets = new object[] { new { label = "Sales", data = values } } };
            HidSalesByCategoryJson.Value = JsonConvert.SerializeObject(payload);
        }

        // Cashier Leaderboard (bar)
        private void BindCashierLeaderboard()
        {
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull();
            int? regId = GetRegisterIdOrNull();

            string sql =
                "SELECT TOP 10 (u.FirstName + ' ' + u.LastName) AS Cashier, SUM(s.Total) AS Sales, COUNT(*) AS Orders " +
                "FROM dbo.Sale s " +
                "LEFT JOIN dbo.[User] u ON u.UserId = s.CashierId " +
                "WHERE (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "AND s.Status IN ('COMPLETED','CLOSED') AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "GROUP BY (u.FirstName + ' ' + u.LastName) " +
                "ORDER BY SUM(s.Total) DESC";

            DataTable dt = Query(sql, shopId, regId, f, t);

            if (dt.Rows.Count == 0)
            {
                var emptyPayload = new
                {
                    labels = new[] { "(No Sales)" },
                    datasets = new object[]
                    {
                        new { label = "Sales", data = new[] { 0.0 } },
                        new { label = "Orders", data = new[] { 0.0 } }
                    }
                };
                HidCashierBoardJson.Value = JsonConvert.SerializeObject(emptyPayload);
                return;
            }

            string[] labels = new string[dt.Rows.Count];
            double[] sales = new double[dt.Rows.Count];
            double[] orders = new double[dt.Rows.Count];

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                labels[i] = Convert.ToString(dt.Rows[i]["Cashier"]);
                sales[i] = dt.Rows[i]["Sales"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["Sales"]);
                orders[i] = dt.Rows[i]["Orders"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["Orders"]);
            }

            var payloadOk = new
            {
                labels = labels,
                datasets = new object[]
                {
                    new { label = "Sales", data = sales },
                    new { label = "Orders", data = orders }
                }
            };
            HidCashierBoardJson.Value = JsonConvert.SerializeObject(payloadOk);
        }

        // Basket Composition (donut) — Items vs GiftCards vs Services (if present)
        private void BindBasketComposition()
        {
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull();
            int? regId = GetRegisterIdOrNull();

            string sql =
                "SELECT Segment, SUM(Amount) AS Amount FROM (" +
                "  SELECT CASE WHEN EXISTS (" +
                "           SELECT 1 FROM dbo.ProductCategory pc " +
                "           JOIN dbo.Category c ON c.CategoryId = pc.CategoryId " +
                "           JOIN dbo.ProductVariant v2 ON v2.ProductId = pc.ProductId " +
                "           WHERE v2.VariantId = v.VariantId AND c.Name LIKE '%gift%')" +
                "       THEN 'Gift Cards' ELSE 'Products' END AS Segment," +
                "       sl.LineTotal AS Amount " +
                "  FROM dbo.SaleLine sl " +
                "  JOIN dbo.Sale s ON s.SaleId = sl.SaleId " +
                "  JOIN dbo.ProductVariant v ON v.VariantId = sl.VariantId " +
                "  WHERE (@ShopId IS NULL OR s.ShopId=@ShopId) " +
                "    AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "    AND s.Status IN ('COMPLETED','CLOSED') " +
                "    AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                ") x " +
                "GROUP BY Segment " +
                "ORDER BY SUM(Amount) DESC";

            DataTable dt = Query(sql, shopId, regId, f, t);

            if (dt.Rows.Count == 0)
            {
                HidBasketCompositionJson.Value = JsonConvert.SerializeObject(
                    new { labels = new[] { "Products", "Gift Cards" }, datasets = new object[] { new { label = "Amount", data = new[] { 0.0, 0.0 } } } }
                );
                return;
            }

            string[] labels = new string[dt.Rows.Count];
            double[] values = new double[dt.Rows.Count];
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                labels[i] = Convert.ToString(dt.Rows[i]["Segment"]);
                values[i] = dt.Rows[i]["Amount"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["Amount"]);
            }

            var payload = new
            {
                labels = labels,
                datasets = new object[] { new { label = "Amount", data = values } }
            };
            HidBasketCompositionJson.Value = JsonConvert.SerializeObject(payload);
        }

        // Top Items / Top Customers / Recent Returns tables + exports
        private void BindTopItems()
        {
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull();
            int? regId = GetRegisterIdOrNull();
            string search = (TxtSearchItems.Text ?? "").Trim();

            string sql =
                "SELECT TOP 50 v.VariantSku, p.Name AS ProductName, SUM(sl.Qty) AS Units, SUM(sl.LineTotal) AS Sales " +
                "FROM dbo.SaleLine sl " +
                "JOIN dbo.Sale s ON s.SaleId=sl.SaleId " +
                "JOIN dbo.ProductVariant v ON v.VariantId=sl.VariantId " +
                "JOIN dbo.Product p ON p.ProductId=v.ProductId " +
                "WHERE (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "AND s.Status IN ('COMPLETED','CLOSED') AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "AND (@Search='' OR p.Name LIKE @Like OR v.VariantSku LIKE @Like) " +
                "GROUP BY v.VariantSku, p.Name ORDER BY SUM(sl.LineTotal) DESC";

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                AddCommon(cmd, shopId, regId, f, t);
                cmd.Parameters.Add("@Search", SqlDbType.NVarChar, 200).Value = search;
                cmd.Parameters.Add("@Like", SqlDbType.NVarChar, 220).Value = "%" + search + "%";
                Db.EnsureOpen(con);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    GvTopItems.DataSource = dt;
                    GvTopItems.DataBind();
                }
            }
        }

        private void BindTopCustomers()
        {
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull();
            int? regId = GetRegisterIdOrNull();
            string search = (TxtSearchCustomers.Text ?? "").Trim();

            string sql =
                "SELECT TOP 50 COALESCE(c.FirstName + ' ' + c.LastName,'(Walk-in)') AS CustomerName, " +
                "COUNT(DISTINCT s.SaleId) AS Orders, SUM(sl.Qty) AS Units, SUM(s.Total) AS Sales " +
                "FROM dbo.Sale s " +
                "LEFT JOIN dbo.Customer c ON c.CustomerId = s.CustomerId " +
                "LEFT JOIN dbo.SaleLine sl ON sl.SaleId = s.SaleId " +
                "WHERE (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "AND s.Status IN ('COMPLETED','CLOSED') AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "AND (@Search='' OR c.FirstName LIKE @Like OR c.LastName LIKE @Like OR c.Email LIKE @Like OR c.Phone LIKE @Like) " +
                "GROUP BY COALESCE(c.FirstName + ' ' + c.LastName,'(Walk-in)') " +
                "ORDER BY SUM(s.Total) DESC";

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                AddCommon(cmd, shopId, regId, f, t);
                cmd.Parameters.Add("@Search", SqlDbType.NVarChar, 200).Value = search;
                cmd.Parameters.Add("@Like", SqlDbType.NVarChar, 220).Value = "%" + search + "%";
                Db.EnsureOpen(con);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    GvTopCustomers.DataSource = dt;
                    GvTopCustomers.DataBind();
                }
            }
        }

        private void BindRecentReturns()
        {
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull();
            int? regId = GetRegisterIdOrNull();

            string sql =
                "SELECT TOP 50 s.CreatedAtUtc, COALESCE(c.FirstName + ' ' + c.LastName,'(Walk-in)') AS CustomerName, " +
                "p.Name AS ProductName, sl.Qty, sl.LineTotal " +
                "FROM dbo.Sale s " +
                "JOIN dbo.SaleLine sl ON sl.SaleId=s.SaleId " +
                "JOIN dbo.ProductVariant v ON v.VariantId=sl.VariantId " +
                "JOIN dbo.Product p ON p.ProductId=v.ProductId " +
                "LEFT JOIN dbo.Customer c ON c.CustomerId=s.CustomerId " +
                "WHERE s.[Type]='RETURN' " +
                "AND (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "AND s.Status IN ('COMPLETED','CLOSED') " +
                "AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "ORDER BY s.CreatedAtUtc DESC";

            DataTable dt = Query(sql, shopId, regId, f, t);
            GvRecentReturns.DataSource = dt;
            GvRecentReturns.DataBind();
        }

        // ======== Reusable utilities, events, exports (used across phases) ========
        private DataTable Query(string sql, int? shopId, int? regId, DateTime fromUtc, DateTime toUtc)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                AddCommon(cmd, shopId, regId, fromUtc, toUtc);
                Db.EnsureOpen(con);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }
        private DataTable Query(string sql, int? shopId, int? regId, DateTime fromUtc, DateTime toUtc, string search)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                AddCommon(cmd, shopId, regId, fromUtc, toUtc);
                cmd.Parameters.Add("@Search", SqlDbType.NVarChar, 200).Value = search ?? "";
                cmd.Parameters.Add("@Like", SqlDbType.NVarChar, 220).Value = "%" + (search ?? "") + "%";
                Db.EnsureOpen(con);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        private string Delta(decimal prev, decimal current)
        {
            if (prev == 0m && current == 0m) return "0%";
            if (prev == 0m) return current > 0 ? "+∞%" : "0%";
            decimal change = ((current - prev) / Math.Abs(prev)) * 100m;
            string arrow = change > 0 ? "▲" : (change < 0 ? "▼" : "➝");
            return string.Format(CultureInfo.InvariantCulture, "{0}{1:0.##}%", arrow, Math.Abs(change));
        }
        private decimal ToDec(object o) { return o == DBNull.Value ? 0m : Convert.ToDecimal(o, CultureInfo.InvariantCulture); }
        private void Toast(string message)
        {
            ScriptManager.RegisterStartupScript(this, this.GetType(), Guid.NewGuid().ToString(), "Toast(" + ToJsString(message) + ");", true);
        }
        private string ToJsString(string s)
        {
            if (s == null) s = "";
            return "'" + s.Replace("\\", "\\\\").Replace("'", "\\'") + "'";
        }

        // Grid events / search events / timer
        protected void GvTopItems_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            GvTopItems.PageIndex = e.NewPageIndex;
            BindTopItems();
        }
        protected void GvTopCustomers_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            GvTopCustomers.PageIndex = e.NewPageIndex;
            BindTopCustomers();
        }
        protected void GvRecentReturns_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            GvRecentReturns.PageIndex = e.NewPageIndex;
            BindRecentReturns();
        }
        protected void TxtSearchItems_TextChanged(object sender, EventArgs e) { BindTopItems(); }
        protected void TxtSearchCustomers_TextChanged(object sender, EventArgs e) { BindTopCustomers(); }

        protected void BtnExportTopItems_Click(object sender, EventArgs e) { WriteCsv("top-items.csv", GetTopItemsTable()); }
        protected void BtnExportTopCustomers_Click(object sender, EventArgs e) { WriteCsv("top-customers.csv", GetTopCustomersTable()); }
        private DataTable GetTopItemsTable()
        {
            DateTime f, t; GetDateRange(out f, out t);
            return Query(
                "SELECT v.VariantSku, p.Name AS ProductName, SUM(sl.Qty) AS Units, SUM(sl.LineTotal) AS Sales " +
                "FROM dbo.SaleLine sl " +
                "JOIN dbo.Sale s ON s.SaleId=sl.SaleId " +
                "JOIN dbo.ProductVariant v ON v.VariantId=sl.VariantId " +
                "JOIN dbo.Product p ON p.ProductId=v.ProductId " +
                "WHERE (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "AND s.Status IN ('COMPLETED','CLOSED') AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "GROUP BY v.VariantSku, p.Name ORDER BY SUM(sl.LineTotal) DESC",
                GetShopIdOrNull(), GetRegisterIdOrNull(), f, t);
        }
        private DataTable GetTopCustomersTable()
        {
            DateTime f, t; GetDateRange(out f, out t);
            return Query(
                "SELECT COALESCE(c.FirstName + ' ' + c.LastName,'(Walk-in)') AS CustomerName, COUNT(DISTINCT s.SaleId) AS Orders, SUM(sl.Qty) AS Units, SUM(s.Total) AS Sales " +
                "FROM dbo.Sale s " +
                "LEFT JOIN dbo.Customer c ON c.CustomerId = s.CustomerId " +
                "LEFT JOIN dbo.SaleLine sl ON sl.SaleId = s.SaleId " +
                "WHERE (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "AND s.Status IN ('COMPLETED','CLOSED') AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "GROUP BY COALESCE(c.FirstName + ' ' + c.LastName,'(Walk-in)') " +
                "ORDER BY SUM(s.Total) DESC",
                GetShopIdOrNull(), GetRegisterIdOrNull(), f, t);
        }
        private void WriteCsv(string filename, DataTable dt)
        {
            Response.Clear();
            Response.ContentType = "text/csv; charset=utf-8";
            Response.AddHeader("Content-Disposition", "attachment; filename=" + filename);
            Response.ContentEncoding = Encoding.UTF8;
            Response.Write('\uFEFF');
            StringBuilder sb = new StringBuilder();
            int i;
            for (i = 0; i < dt.Columns.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(Quote(dt.Columns[i].ColumnName));
            }
            sb.AppendLine();
            foreach (DataRow r in dt.Rows)
            {
                for (i = 0; i < dt.Columns.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    string s = r[i] == null ? "" : Convert.ToString(r[i], CultureInfo.InvariantCulture);
                    sb.Append(Quote(s));
                }
                sb.AppendLine();
            }
            Response.Write(sb.ToString());
            Response.End();
        }
        private string Quote(string value)
        {
            if (string.IsNullOrEmpty(value)) return "\"\"";
            string escaped = value.Replace("\"", "\"\"");
            return "\"" + escaped + "\"";
        }

        // Filter actions
        protected void BtnApply_ServerClick(object sender, EventArgs e)
        {
            BindRegisters();
            BindAll();
            Toast("Dashboard updated.");
        }
        protected void BtnClear_ServerClick(object sender, EventArgs e)
        {
            ApplyDefaultDates7d();
            if (DdShop.Items.Count > 0) DdShop.SelectedIndex = 0;
            BindRegisters();
            TxtSearchItems.Text = "";
            TxtSearchCustomers.Text = "";
            BindAll();
            Toast("Filters cleared.");
        }
        protected void ChipToday_ServerClick(object sender, EventArgs e) { ApplyToday(); BindAll(); }
        protected void Chip7_ServerClick(object sender, EventArgs e) { ApplyLastDays(7); BindAll(); }
        protected void Chip30_ServerClick(object sender, EventArgs e) { ApplyLastDays(30); BindAll(); }
        protected void ChipYtd_ServerClick(object sender, EventArgs e) { ApplyYtd(); BindAll(); }

        protected void DdAutoRefresh_SelectedIndexChanged(object sender, EventArgs e)
        {
            int interval;
            if (int.TryParse(DdAutoRefresh.SelectedValue, out interval))
            {
                RefreshTimer.Enabled = interval > 0;
                RefreshTimer.Interval = interval > 0 ? interval : 60000;
            }
        }
        protected void RefreshTimer_Tick(object sender, EventArgs e) { BindAll(); }

        // ===================== PHASE 2 (part) =====================

        // Net vs Gross (line)
        private void BindNetVsGross()
        {
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull();
            int? regId = GetRegisterIdOrNull();

            string sql =
                "SELECT CONVERT(date, s.CreatedAtUtc) AS Bucket, " +
                "SUM(CASE WHEN s.[Type]='SALE' THEN s.Total ELSE 0 END) AS GrossSales, " +
                "SUM(s.Total - s.DiscountTotal) AS NetSales " +
                "FROM dbo.Sale s " +
                "WHERE (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "AND s.Status IN ('COMPLETED','CLOSED') " +
                "AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "GROUP BY CONVERT(date, s.CreatedAtUtc) ORDER BY Bucket";

            DataTable dt = Query(sql, shopId, regId, f, t);

            if (dt.Rows.Count == 0)
            {
                HidNetVsGrossJson.Value = JsonConvert.SerializeObject(new
                {
                    labels = new[] { DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) },
                    datasets = new object[] {
                        new { label = "Gross Sales", data = new[] { 0.0 } },
                        new { label = "Net Sales", data = new[] { 0.0 } }
                    }
                });
                return;
            }

            string[] labels = new string[dt.Rows.Count];
            double[] gross = new double[dt.Rows.Count];
            double[] net = new double[dt.Rows.Count];

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                labels[i] = Convert.ToDateTime(dt.Rows[i]["Bucket"]).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                gross[i] = dt.Rows[i]["GrossSales"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["GrossSales"]);
                net[i] = dt.Rows[i]["NetSales"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["NetSales"]);
            }

            var payload = new
            {
                labels = labels,
                datasets = new object[]
                {
                    new { label = "Gross Sales", data = gross },
                    new { label = "Net Sales", data = net }
                }
            };
            HidNetVsGrossJson.Value = JsonConvert.SerializeObject(payload);
        }

        // Returns Trend (line)
        private void BindReturnsTrend()
        {
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull();
            int? regId = GetRegisterIdOrNull();

            string sql =
                "SELECT CONVERT(date, s.CreatedAtUtc) AS Bucket, SUM(s.Total) AS ReturnValue " +
                "FROM dbo.Sale s " +
                "WHERE s.[Type]='RETURN' AND (@ShopId IS NULL OR s.ShopId=@ShopId) " +
                "AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "AND s.Status IN ('COMPLETED','CLOSED') " +
                "AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "GROUP BY CONVERT(date, s.CreatedAtUtc) ORDER BY Bucket";

            DataTable dt = Query(sql, shopId, regId, f, t);
            if (dt.Rows.Count == 0)
            {
                HidReturnsTrendJson.Value = JsonConvert.SerializeObject(new
                {
                    labels = new[] { DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) },
                    datasets = new object[] { new { label = "Returns", data = new[] { 0.0 }, fill = false, tension = 0.25 } }
                });
                return;
            }

            string[] labels = new string[dt.Rows.Count];
            double[] values = new double[dt.Rows.Count];
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                labels[i] = Convert.ToDateTime(dt.Rows[i]["Bucket"]).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                values[i] = dt.Rows[i]["ReturnValue"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["ReturnValue"]);
            }

            var payload = new { labels = labels, datasets = new object[] { new { label = "Returns", data = values, fill = false, tension = 0.25 } } };
            HidReturnsTrendJson.Value = JsonConvert.SerializeObject(payload);
        }


        private void BindSupplierKpis()
        {
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull(); int? regId = GetRegisterIdOrNull();

            // Fill Rate: % of PO lines fully received within the date range (by PO.OrderedAtUtc)
            string sqlFill =
                "SELECT (SUM(CASE WHEN pol.QtyReceived >= pol.QtyOrdered THEN 1 ELSE 0 END) * 100.0) / NULLIF(COUNT(*),0) AS FillRatePct " +
                "FROM dbo.PurchaseOrderLine pol " +
                "JOIN dbo.PurchaseOrder po ON po.POId = pol.POId " +
                "WHERE po.OrderedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "AND (@ShopId IS NULL OR po.ShopId = @ShopId)";

            decimal fillPct = 0m;
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(sqlFill, con))
            {
                AddCommon(cmd, shopId, regId, f, t);
                Db.EnsureOpen(con);
                object o = cmd.ExecuteScalar();
                fillPct = o == null || o == DBNull.Value ? 0m : Convert.ToDecimal(o, CultureInfo.InvariantCulture);
            }

            // Avg Supplier Lead Time (days): PO.ReceivedAtUtc - PO.OrderedAtUtc where received exists in range
            string sqlLead =
                "SELECT AVG(DATEDIFF(day, po.OrderedAtUtc, po.ReceivedAtUtc)) AS AvgDays " +
                "FROM dbo.PurchaseOrder po " +
                "WHERE po.ReceivedAtUtc IS NOT NULL " +
                "AND po.ReceivedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "AND (@ShopId IS NULL OR po.ShopId = @ShopId)";

            decimal leadDays = 0m;
            using (SqlConnection con2 = Db.GetConnection())
            using (SqlCommand cmd2 = new SqlCommand(sqlLead, con2))
            {
                AddCommon(cmd2, shopId, regId, f, t);
                Db.EnsureOpen(con2);
                object o2 = cmd2.ExecuteScalar();
                leadDays = o2 == null || o2 == DBNull.Value ? 0m : Convert.ToDecimal(o2, CultureInfo.InvariantCulture);
            }

            KpiSupplierFillRate.Text = fillPct.ToString("0.##", CultureInfo.InvariantCulture) + "%";
            KpiAvgLeadTime.Text = Math.Round(leadDays, 1).ToString("0.#", CultureInfo.InvariantCulture) + " days";
        }
        
        private void BindSupplierPerformance()
        {
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull(); int? regId = GetRegisterIdOrNull();

            string sql =
                "SELECT TOP 10 " +
                "  COALESCE(s.Name, 'Supplier #' + CONVERT(varchar(20), po.SupplierId)) AS Supplier, " +
                "  SUM(pol.QtyOrdered * ISNULL(pol.CostPrice,0)) AS Spend, " +
                "  SUM(pol.QtyReceived) AS UnitsReceived " +
                "FROM dbo.PurchaseOrderLine pol " +
                "JOIN dbo.PurchaseOrder po ON po.POId = pol.POId " +
                "LEFT JOIN dbo.Supplier s ON s.SupplierId = po.SupplierId " +
                "WHERE po.OrderedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "AND (@ShopId IS NULL OR po.ShopId = @ShopId) " +
                "GROUP BY COALESCE(s.Name, 'Supplier #' + CONVERT(varchar(20), po.SupplierId)) " +
                "ORDER BY Spend DESC";

            DataTable dt = Query(sql, shopId, regId, f, t);
            if (dt.Rows.Count == 0)
            {
                HidSupplierPerfJson.Value = JsonConvert.SerializeObject(new
                {
                    labels = new[] { "(No Data)" },
                    datasets = new object[] {
                new { label = "Spend", data = new[] { 0.0 } },
                new { label = "Units Received", data = new[] { 0.0 } }
            }
                });
                return;
            }

            string[] labels = new string[dt.Rows.Count];
            double[] spend = new double[dt.Rows.Count];
            double[] units = new double[dt.Rows.Count];
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                labels[i] = Convert.ToString(dt.Rows[i]["Supplier"]);
                spend[i] = dt.Rows[i]["Spend"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["Spend"]);
                units[i] = dt.Rows[i]["UnitsReceived"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["UnitsReceived"]);
            }

            HidSupplierPerfJson.Value = JsonConvert.SerializeObject(new
            {
                labels = labels,
                datasets = new object[] {
            new { label = "Spend", data = spend },
            new { label = "Units Received", data = units }
        }
            });
        }

        private void BindStockAging()
        {
            // Range not critical here, but keep consistent filters + parameters
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull(); int? regId = GetRegisterIdOrNull();

            // Compute last inbound (positive) stock transaction date per variant for selected shop
            // Ignore RESERVE/UNRESERVE because they don't actually move on-hand.
            string sql =
                "WITH LastInbound AS ( " +
                "  SELECT st.VariantId, MAX(st.CreatedAtUtc) AS LastReceived " +
                "  FROM dbo.StockTxn st " +
                "  WHERE (@ShopId IS NULL OR st.ShopId=@ShopId) " +
                "    AND st.QtyDelta > 0 " +
                "    AND (st.TxnType IS NULL OR st.TxnType NOT IN ('RESERVE','UNRESERVE')) " +
                "  GROUP BY st.VariantId " +
                "), A AS ( " +
                "  SELECT v.VariantSku, ISNULL(s.OnHand,0) AS OnHand, " +
                "         DATEDIFF(day, li.LastReceived, SYSUTCDATETIME()) AS AgeDays " +
                "  FROM dbo.ProductVariant v " +
                "  LEFT JOIN dbo.Stock s " +
                "    ON s.VariantId=v.VariantId AND (@ShopId IS NULL OR s.ShopId=@ShopId) " +
                "  LEFT JOIN LastInbound li ON li.VariantId=v.VariantId " +
                "  WHERE (@ShopId IS NULL OR s.ShopId=@ShopId) " +
                ") " +
                "SELECT Bucket, SUM(OnHand) AS Qty " +
                "FROM ( " +
                "  SELECT CASE " +
                "           WHEN OnHand <= 0 THEN 'No Stock' " +
                "           WHEN AgeDays IS NULL THEN 'Unknown' " +
                "           WHEN AgeDays <= 30 THEN '0-30' " +
                "           WHEN AgeDays <= 60 THEN '31-60' " +
                "           WHEN AgeDays <= 90 THEN '61-90' " +
                "           ELSE '90+' END AS Bucket, OnHand " +
                "  FROM A " +
                ") x " +
                "GROUP BY Bucket " +
                "ORDER BY CASE Bucket " +
                "           WHEN '0-30' THEN 1 " +
                "           WHEN '31-60' THEN 2 " +
                "           WHEN '61-90' THEN 3 " +
                "           WHEN '90+' THEN 4 " +
                "           WHEN 'Unknown' THEN 5 " +
                "           ELSE 6 " +
                "         END;";

            DataTable dt = Query(sql, shopId, regId, f, t);

            if (dt == null || dt.Rows.Count == 0)
            {
                // Always render a chart, even if no data
                HidStockAgingJson.Value = JsonConvert.SerializeObject(
                    new
                    {
                        labels = new[] { "(No Stock)" },
                        datasets = new object[] { new { label = "Qty", data = new[] { 0.0 } } }
                    }
                );
                return;
            }

            string[] labels = new string[dt.Rows.Count];
            double[] qty = new double[dt.Rows.Count];
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                labels[i] = Convert.ToString(dt.Rows[i]["Bucket"]);
                qty[i] = dt.Rows[i]["Qty"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["Qty"]);
            }

            HidStockAgingJson.Value = JsonConvert.SerializeObject(new
            {
                labels = labels,
                datasets = new object[] { new { label = "Qty", data = qty } }
            });
        }


        private void BindLowStock()
        {
            // Threshold: use constant 5 since schema has no ReorderPoint
            // When you add a proper threshold column later, swap the CAST(5...) usages.
            string sql =
                "WITH Inv AS ( " +
                "  SELECT v.VariantSku, p.Name AS ProductName, " +
                "         SUM(ISNULL(s.OnHand,0)) AS OnHand " +
                "  FROM dbo.ProductVariant v " +
                "  JOIN dbo.Product p ON p.ProductId = v.ProductId " +
                "  LEFT JOIN dbo.Stock s " +
                "    ON s.VariantId = v.VariantId " +
                "   AND (@ShopId IS NULL OR s.ShopId = @ShopId) " +
                "  GROUP BY v.VariantSku, p.Name " +
                ") " +
                "SELECT TOP 100 VariantSku, ProductName, OnHand, " +
                "       CAST(5 AS decimal(18,4)) AS ReorderPoint " +
                "FROM Inv " +
                "WHERE OnHand <= 5 " +
                "ORDER BY OnHand ASC, VariantSku ASC;";

            DateTime f, t; GetDateRange(out f, out t); // not used in SQL but provided for consistent param binding
            DataTable dt = Query(sql, GetShopIdOrNull(), GetRegisterIdOrNull(), f, t);

            GvLowStock.DataSource = dt;
            GvLowStock.DataBind();
        }


        private void BindSupplierPerformanceGrid()
        {
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull(); int? regId = GetRegisterIdOrNull();

            string sql =
                "SELECT " +
                "  COALESCE(s.Name, 'Supplier #' + CONVERT(varchar(20), po.SupplierId)) AS Supplier, " +
                "  COUNT(DISTINCT po.POId) AS Orders, " +
                "  SUM(pol.QtyOrdered) AS UnitsOrdered, " +
                "  SUM(pol.QtyReceived) AS UnitsReceived, " +
                "  AVG(CASE WHEN pol.QtyReceived >= pol.QtyOrdered THEN 1.0 ELSE 0.0 END) * 100 AS FillRatePct " +
                "FROM dbo.PurchaseOrder po " +
                "LEFT JOIN dbo.PurchaseOrderLine pol ON pol.POId = po.POId " +
                "LEFT JOIN dbo.Supplier s ON s.SupplierId = po.SupplierId " +
                "WHERE po.OrderedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "AND (@ShopId IS NULL OR po.ShopId = @ShopId) " +
                "GROUP BY COALESCE(s.Name, 'Supplier #' + CONVERT(varchar(20), po.SupplierId)) " +
                "ORDER BY FillRatePct DESC";

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                AddCommon(cmd, shopId, regId, f, t);
                Db.EnsureOpen(con);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    GvSupplierPerf.DataSource = dt;
                    GvSupplierPerf.DataBind();
                }
            }
        }



        private void BindCategoryContribution()
        {
            DateTime f, t; GetDateRange(out f, out t);
            int? shopId = GetShopIdOrNull(); int? regId = GetRegisterIdOrNull();

            string sql =
                "WITH CatSales AS (" +
                "  SELECT ISNULL(c.Name,'(Uncategorized)') AS Category, SUM(sl.LineTotal) AS Sales " +
                "  FROM dbo.SaleLine sl " +
                "  JOIN dbo.Sale s ON s.SaleId=sl.SaleId " +
                "  JOIN dbo.ProductVariant v ON v.VariantId=sl.VariantId " +
                "  JOIN dbo.Product p ON p.ProductId=v.ProductId " +
                "  LEFT JOIN dbo.ProductCategory pc ON pc.ProductId=p.ProductId " +
                "  LEFT JOIN dbo.Category c ON c.CategoryId=pc.CategoryId " +
                "  WHERE (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "  AND s.Status IN ('COMPLETED','CLOSED') AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "  GROUP BY ISNULL(c.Name,'(Uncategorized)')" +
                "), Tot AS (SELECT SUM(Sales) AS Total FROM CatSales) " +
                "SELECT Category, CASE WHEN t.Total=0 THEN 0 ELSE (cs.Sales*100.0/t.Total) END AS Pct " +
                "FROM CatSales cs CROSS JOIN Tot t ORDER BY Pct DESC";

            DataTable dt = Query(sql, shopId, regId, f, t);
            if (dt.Rows.Count == 0)
            {
                HidCategoryContributionJson.Value = JsonConvert.SerializeObject(new { labels = new[] { "(No Sales)" }, datasets = new object[] { new { label = "% of Sales", data = new[] { 0.0 } } } });
                return;
            }

            string[] labels = new string[dt.Rows.Count];
            double[] pct = new double[dt.Rows.Count];
            int i;
            for (i = 0; i < dt.Rows.Count; i++)
            {
                labels[i] = Convert.ToString(dt.Rows[i]["Category"]);
                pct[i] = dt.Rows[i]["Pct"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["Pct"]);
            }
            HidCategoryContributionJson.Value = JsonConvert.SerializeObject(new { labels = labels, datasets = new object[] { new { label = "% of Sales", data = pct } } });
        }

        // ===================== PHASE 4 — Realtime =====================

        private void BindRealtimeKpis()
        {
            int? shopId = GetShopIdOrNull(); int? regId = GetRegisterIdOrNull();
            DateTime now = DateTime.UtcNow;

            // Active shifts (open clock-ins)
            string sqlShifts =
                "SELECT COUNT(*) " +
                "FROM dbo.Shift sh " +
                "WHERE sh.OpenedAtUtc IS NOT NULL " +
                "  AND sh.ClosedAtUtc IS NULL " +
                "  AND sh.Status='OPEN' " +
                "  AND (@ShopId IS NULL OR sh.ShopId=@ShopId) " +
                "  AND (@RegisterId IS NULL OR sh.RegisterId=@RegisterId);";

            int active = 0;
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(sqlShifts, con))
            {
                // Dummy range values to satisfy AddCommon signature
                AddCommon(cmd, shopId, regId, now.AddDays(-1), now);
                Db.EnsureOpen(con);
                object o = cmd.ExecuteScalar();
                active = o == DBNull.Value || o == null ? 0 : Convert.ToInt32(o);
            }
            KpiActiveShifts.Text = active.ToString(CultureInfo.InvariantCulture);

            // Current till balance = sum over all OPEN shifts of (OpeningFloat + SUM(CashTxn.Amount))
            string sqlTill =
                "WITH OpenShifts AS ( " +
                "   SELECT sh.ShiftId, sh.OpeningFloat " +
                "   FROM dbo.Shift sh " +
                "   WHERE sh.ClosedAtUtc IS NULL AND sh.Status='OPEN' " +
                "     AND (@ShopId IS NULL OR sh.ShopId=@ShopId) " +
                "     AND (@RegisterId IS NULL OR sh.RegisterId=@RegisterId) " +
                ") " +
                "SELECT ISNULL(SUM(os.OpeningFloat + ISNULL(ct.SumAmt,0)),0) AS TillBalance " +
                "FROM OpenShifts os " +
                "LEFT JOIN ( " +
                "   SELECT ShiftId, SUM(Amount) AS SumAmt " +
                "   FROM dbo.CashTxn " +
                "   WHERE ShiftId IN (SELECT ShiftId FROM OpenShifts) " +
                "   GROUP BY ShiftId " +
                ") ct ON ct.ShiftId = os.ShiftId;";

            decimal bal = 0m;
            using (SqlConnection con2 = Db.GetConnection())
            using (SqlCommand cmd2 = new SqlCommand(sqlTill, con2))
            {
                AddCommon(cmd2, shopId, regId, now.AddDays(-1), now);
                Db.EnsureOpen(con2);
                object o2 = cmd2.ExecuteScalar();
                bal = o2 == DBNull.Value || o2 == null ? 0m : Convert.ToDecimal(o2, CultureInfo.InvariantCulture);
            }
            KpiTillBalance.Text = bal.ToString("N2", CultureInfo.InvariantCulture);
        }

        private void BindLiveSalesFeed()
        {
            DateTime f = DateTime.UtcNow.AddHours(-6); // last 6 hours, independent of page range
            DateTime t = DateTime.UtcNow;
            int? shopId = GetShopIdOrNull(); int? regId = GetRegisterIdOrNull();

            string sql =
      "SELECT TOP 10 s.CreatedAtUtc, (u.FirstName + ' ' + u.LastName) AS Cashier, " +
      "s.DocNo AS ReceiptNo, s.Total " +
      "FROM dbo.Sale s " +
      "LEFT JOIN dbo.[User] u ON u.UserId = s.CashierId " +
      "WHERE s.Status IN ('COMPLETED','CLOSED') " +
      "AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
      "AND (@ShopId IS NULL OR s.ShopId=@ShopId) " +
      "AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
      "ORDER BY s.CreatedAtUtc DESC";


            DataTable dt = Query(sql, shopId, regId, f, t);
            GvLiveSales.DataSource = dt;
            GvLiveSales.DataBind();
        }

        private void BindShiftActivity()
        {
            DateTime today = DateTime.UtcNow.Date;
            DateTime f = today; DateTime t = today.AddDays(1).AddTicks(-1);
            int? shopId = GetShopIdOrNull(); int? regId = GetRegisterIdOrNull();

            string sql =
                "SELECT DATEPART(hour, s.CreatedAtUtc) AS Hr, SUM(CASE WHEN s.[Type]='SALE' THEN s.Total ELSE -s.Total END) AS Sales " +
                "FROM dbo.Sale s " +
                "WHERE s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "AND (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "AND s.Status IN ('COMPLETED','CLOSED') " +
                "GROUP BY DATEPART(hour, s.CreatedAtUtc) ORDER BY Hr";

            DataTable dt = Query(sql, shopId, regId, f, t);

            string[] labels;
            double[] values;

            if (dt.Rows.Count == 0)
            {
                labels = new[] { "0" }; values = new[] { 0.0 };
            }
            else
            {
                labels = new string[dt.Rows.Count];
                values = new double[dt.Rows.Count];
                int i;
                for (i = 0; i < dt.Rows.Count; i++)
                {
                    labels[i] = Convert.ToString(dt.Rows[i]["Hr"]);
                    values[i] = dt.Rows[i]["Sales"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["Sales"]);
                }
            }

            HidShiftActivityJson.Value = JsonConvert.SerializeObject(new { labels = labels, datasets = new object[] { new { label = "Sales", data = values, fill = false, tension = 0.25 } } });
        }

        private void BindHourlyLive()
        {
            DateTime f = DateTime.UtcNow.AddHours(-12);
            DateTime t = DateTime.UtcNow;
            int? shopId = GetShopIdOrNull(); int? regId = GetRegisterIdOrNull();

            string sql =
                "SELECT CONVERT(varchar(13), s.CreatedAtUtc, 120) AS Bucket, SUM(CASE WHEN s.[Type]='SALE' THEN s.Total ELSE -s.Total END) AS Sales " +
                "FROM dbo.Sale s " +
                "WHERE s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "AND (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "AND s.Status IN ('COMPLETED','CLOSED') " +
                "GROUP BY CONVERT(varchar(13), s.CreatedAtUtc, 120) ORDER BY Bucket";

            DataTable dt = Query(sql, shopId, regId, f, t);
            if (dt.Rows.Count == 0)
            {
                HidHourlySalesJson.Value = JsonConvert.SerializeObject(new { labels = new[] { "(No Sales)" }, datasets = new object[] { new { label = "Sales", data = new[] { 0.0 } } } });
                return;
            }

            string[] labels = new string[dt.Rows.Count];
            double[] values = new double[dt.Rows.Count];
            int i;
            for (i = 0; i < dt.Rows.Count; i++)
            {
                labels[i] = Convert.ToString(dt.Rows[i]["Bucket"]);
                values[i] = dt.Rows[i]["Sales"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["Sales"]);
            }
            HidHourlySalesJson.Value = JsonConvert.SerializeObject(new { labels = labels, datasets = new object[] { new { label = "Sales", data = values } } });
        }

        // ===================== PHASE 5 — Predictive & AI (naive baseline) =====================

        // Simple baseline forecast: next 7 days = average of last 28 days per weekday
        private void BindPredictedSalesAndItems()
        {
            DateTime today = DateTime.UtcNow.Date;
            DateTime fHist = today.AddDays(-28);
            DateTime tHist = today.AddDays(-1);
            int? shopId = GetShopIdOrNull(); int? regId = GetRegisterIdOrNull();

            // History by weekday
            string sqlHist =
                "SELECT DATENAME(weekday, CONVERT(date, s.CreatedAtUtc)) AS Wd, SUM(CASE WHEN s.[Type]='SALE' THEN s.Total ELSE -s.Total END) AS Sales " +
                "FROM dbo.Sale s " +
                "WHERE s.Status IN ('COMPLETED','CLOSED') AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "AND (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "GROUP BY DATENAME(weekday, CONVERT(date, s.CreatedAtUtc))";

            DataTable dt = Query(sqlHist, shopId, regId, fHist, tHist);

            // Build weekday averages
            System.Collections.Generic.Dictionary<string, double> avgByWd = new System.Collections.Generic.Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            int i;
            for (i = 0; i < dt.Rows.Count; i++)
            {
                string wd = Convert.ToString(dt.Rows[i]["Wd"]);
                double val = dt.Rows[i]["Sales"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["Sales"]);
                avgByWd[wd] = val / 4.0; // 4 weeks
            }

            // Forecast next 7 calendar days by weekday average
            double totalForecast = 0.0;
            System.Collections.Generic.List<string> labels = new System.Collections.Generic.List<string>();
            System.Collections.Generic.List<double> values = new System.Collections.Generic.List<double>();
            DateTime d = today;
            for (i = 0; i < 7; i++)
            {
                string wdName = d.ToString("dddd", CultureInfo.InvariantCulture);
                double val;
                if (!avgByWd.TryGetValue(wdName, out val)) val = 0.0;
                labels.Add(d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                values.Add(val);
                totalForecast += val;
                d = d.AddDays(1);
            }

            KpiPredictedSales.Text = totalForecast.ToString("N2", CultureInfo.InvariantCulture);

            // Predicted Top Items (baseline = top items last 14 days)
            DateTime itemsFrom = today.AddDays(-14);
            DateTime itemsTo = today.AddDays(-1);
            string sqlItems =
                "SELECT TOP 5 p.Name AS ProductName, SUM(sl.Qty) AS Units " +
                "FROM dbo.SaleLine sl " +
                "JOIN dbo.Sale s ON s.SaleId=sl.SaleId " +
                "JOIN dbo.ProductVariant v ON v.VariantId=sl.VariantId " +
                "JOIN dbo.Product p ON p.ProductId=v.ProductId " +
                "WHERE s.Status IN ('COMPLETED','CLOSED') AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "AND (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "GROUP BY p.Name ORDER BY SUM(sl.Qty) DESC";

            DataTable top = Query(sqlItems, shopId, regId, itemsFrom, itemsTo);
            BlPredictedTopItems.Items.Clear();
            if (top.Rows.Count == 0)
            {
                BlPredictedTopItems.Items.Add("(No Data)");
            }
            else
            {
                for (i = 0; i < top.Rows.Count; i++)
                {
                    string line = Convert.ToString(top.Rows[i]["ProductName"]) + " — " +
                                  (top.Rows[i]["Units"] == DBNull.Value ? "0" : Convert.ToInt32(top.Rows[i]["Units"]).ToString(CultureInfo.InvariantCulture)) + " u.";
                    BlPredictedTopItems.Items.Add(line);
                }
            }

            // Save predictive trend payload
            HidPredictiveTrendJson.Value = JsonConvert.SerializeObject(new
            {
                labels = labels.ToArray(),
                datasets = new object[] { new { label = "Forecast", data = values.ToArray(), fill = false, tension = 0.25 } }
            });
        }

        private void BindPredictiveTrend()
        {
            // Filled by BindPredictedSalesAndItems; kept as separate call for clarity
            if (string.IsNullOrEmpty(HidPredictiveTrendJson.Value))
            {
                HidPredictiveTrendJson.Value = JsonConvert.SerializeObject(new
                {
                    labels = new[] { DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) },
                    datasets = new object[] { new { label = "Forecast", data = new[] { 0.0 } } }
                });
            }
        }

        private void BindPredictedCategory()
        {
            // Baseline: distribute forecast proportionally to last 14 days category share
            DateTime f = DateTime.UtcNow.Date.AddDays(-14);
            DateTime t = DateTime.UtcNow.Date.AddDays(-1);
            int? shopId = GetShopIdOrNull(); int? regId = GetRegisterIdOrNull();

            string sql =
                "WITH Cat AS ( " +
                "  SELECT ISNULL(c.Name,'(Uncategorized)') AS Category, SUM(sl.LineTotal) AS Sales " +
                "  FROM dbo.SaleLine sl " +
                "  JOIN dbo.Sale s ON s.SaleId=sl.SaleId " +
                "  JOIN dbo.ProductVariant v ON v.VariantId=sl.VariantId " +
                "  JOIN dbo.Product p ON p.ProductId=v.ProductId " +
                "  LEFT JOIN dbo.ProductCategory pc ON pc.ProductId=p.ProductId " +
                "  LEFT JOIN dbo.Category c ON c.CategoryId=pc.CategoryId " +
                "  WHERE s.Status IN ('COMPLETED','CLOSED') AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "  AND (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "  GROUP BY ISNULL(c.Name,'(Uncategorized)')" +
                "), Tot AS (SELECT SUM(Sales) AS Total FROM Cat) " +
                "SELECT Category, CASE WHEN t.Total=0 THEN 0 ELSE (c.Sales*100.0/t.Total) END AS Pct " +
                "FROM Cat c CROSS JOIN Tot t ORDER BY Pct DESC";

            DataTable dt = Query(sql, shopId, regId, f, t);
            if (dt.Rows.Count == 0)
            {
                HidPredictedCategoryJson.Value = JsonConvert.SerializeObject(new { labels = new[] { "(No Data)" }, datasets = new object[] { new { label = "% of Forecast", data = new[] { 0.0 } } } });
                return;
            }

            string[] labels = new string[dt.Rows.Count];
            double[] pct = new double[dt.Rows.Count];
            int i;
            for (i = 0; i < dt.Rows.Count; i++)
            {
                labels[i] = Convert.ToString(dt.Rows[i]["Category"]);
                pct[i] = dt.Rows[i]["Pct"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["Pct"]);
            }
            HidPredictedCategoryJson.Value = JsonConvert.SerializeObject(new { labels = labels, datasets = new object[] { new { label = "% of Forecast", data = pct } } });
        }

        private void BindClvDistribution()
        {
            // CLV baseline: total net sales per customer (all time), bucketed
            int? shopId = GetShopIdOrNull(); int? regId = GetRegisterIdOrNull();
            DateTime f = DateTime.UtcNow.AddYears(-10); // wide window
            DateTime t = DateTime.UtcNow;

            string sql =
                "WITH Cust AS ( " +
                "  SELECT COALESCE(c.CustomerId,0) AS CustomerId, SUM(CASE WHEN s.[Type]='SALE' THEN s.Total ELSE -s.Total END) AS NetSales " +
                "  FROM dbo.Sale s LEFT JOIN dbo.Customer c ON c.CustomerId=s.CustomerId " +
                "  WHERE s.Status IN ('COMPLETED','CLOSED') " +
                "  AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "  AND (@ShopId IS NULL OR s.ShopId=@ShopId) AND (@RegisterId IS NULL OR s.RegisterId=@RegisterId) " +
                "  GROUP BY COALESCE(c.CustomerId,0) " +
                ") " +
                "SELECT Bucket, COUNT(*) AS Cnt FROM ( " +
                "  SELECT CASE " +
                "    WHEN NetSales < 100 THEN '<100' " +
                "    WHEN NetSales < 250 THEN '100-249' " +
                "    WHEN NetSales < 500 THEN '250-499' " +
                "    WHEN NetSales < 1000 THEN '500-999' " +
                "    ELSE '1000+' END AS Bucket " +
                "  FROM Cust ) x GROUP BY Bucket " +
                "ORDER BY CASE Bucket WHEN '<100' THEN 1 WHEN '100-249' THEN 2 WHEN '250-499' THEN 3 WHEN '500-999' THEN 4 ELSE 5 END";

            DataTable dt = Query(sql, shopId, regId, f, t);
            if (dt.Rows.Count == 0)
            {
                HidClvDistJson.Value = JsonConvert.SerializeObject(new { labels = new[] { "(No Customers)" }, datasets = new object[] { new { label = "Customers", data = new[] { 0.0 } } } });
                return;
            }

            string[] labels = new string[dt.Rows.Count];
            double[] cnt = new double[dt.Rows.Count];
            int i;
            for (i = 0; i < dt.Rows.Count; i++)
            {
                labels[i] = Convert.ToString(dt.Rows[i]["Bucket"]);
                cnt[i] = dt.Rows[i]["Cnt"] == DBNull.Value ? 0.0 : Convert.ToDouble(dt.Rows[i]["Cnt"]);
            }
            HidClvDistJson.Value = JsonConvert.SerializeObject(new { labels = labels, datasets = new object[] { new { label = "Customers", data = cnt } } });
        }

        private void BindForecastReorder()
        {
            // Baseline: next 14 days demand (avg daily demand over last 28 days) vs OnHand
            DateTime today = DateTime.UtcNow.Date;
            DateTime f = today.AddDays(-28);
            DateTime t = today.AddDays(-1);
            int? shopId = GetShopIdOrNull(); int? regId = GetRegisterIdOrNull();

            string sql =
                // Daily demand per variant over the lookback window (returns negative)
                "WITH Daily AS ( " +
                "  SELECT sl.VariantId, CONVERT(date, s.CreatedAtUtc) AS D, " +
                "         SUM(CASE WHEN s.[Type] = 'SALE' THEN sl.Qty ELSE -sl.Qty END) AS QtyDay " +
                "  FROM dbo.SaleLine sl " +
                "  JOIN dbo.Sale s ON s.SaleId = sl.SaleId " +
                "  WHERE s.Status IN ('COMPLETED','CLOSED') " +
                "    AND s.CreatedAtUtc BETWEEN @FromUtc AND @ToUtc " +
                "    AND (@ShopId IS NULL OR s.ShopId = @ShopId) " +
                "    AND (@RegisterId IS NULL OR s.RegisterId = @RegisterId) " +
                "  GROUP BY sl.VariantId, CONVERT(date, s.CreatedAtUtc) " +
                "), Hist AS ( " +
                "  SELECT VariantId, AVG(CAST(QtyDay AS float)) * 14.0 AS F14 " + // average per day * 14 days
                "  FROM Daily " +
                "  GROUP BY VariantId " +
                "), Stock AS ( " +
                "  SELECT s.VariantId, SUM(ISNULL(s.OnHand,0)) AS OnHand " +
                "  FROM dbo.Stock s " +
                "  WHERE (@ShopId IS NULL OR s.ShopId = @ShopId) " +
                "  GROUP BY s.VariantId " +
                ") " +
                "SELECT TOP 50 v.VariantSku, p.Name AS ProductName, " +
                "       ISNULL(st.OnHand,0) AS OnHand, ISNULL(h.F14,0) AS Forecast14, " +
                "       CASE WHEN ISNULL(h.F14,0) > ISNULL(st.OnHand,0) " +
                "            THEN CEILING(ISNULL(h.F14,0) - ISNULL(st.OnHand,0)) ELSE 0 END AS ReorderQty " +
                "FROM dbo.ProductVariant v " +
                "JOIN dbo.Product p ON p.ProductId = v.ProductId " +
                "LEFT JOIN Stock st ON st.VariantId = v.VariantId " +
                "LEFT JOIN Hist h ON h.VariantId = v.VariantId " +
                "WHERE ISNULL(h.F14,0) > 0 " +
                "ORDER BY ReorderQty DESC, v.VariantSku ASC;";

            DataTable dt = Query(sql, shopId, regId, f, t);
            GvForecastReorder.DataSource = dt;
            GvForecastReorder.DataBind();
        }

























    }
}
