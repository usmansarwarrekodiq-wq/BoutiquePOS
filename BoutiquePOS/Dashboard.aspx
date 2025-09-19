<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Dashboard.aspx.cs" Inherits="BoutiquePOS.Web.Dashboard" MasterPageFile="~/Site.Master" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server">
        <Scripts>
           
            <asp:ScriptReference Path="https://cdn.jsdelivr.net/npm/chart.js@4.4.3/dist/chart.umd.min.js" />
           
            <asp:ScriptReference Path="https://cdn.jsdelivr.net/npm/jspdf@2.5.1/dist/jspdf.umd.min.js" />
            <asp:ScriptReference Path="https://cdn.jsdelivr.net/npm/jspdf-autotable@3.8.2/dist/jspdf.plugin.autotable.min.js" />
    
            <asp:ScriptReference Path="https://cdn.jsdelivr.net/npm/file-saver@2.0.5/dist/FileSaver.min.js" />
        </Scripts>
    </asp:ScriptManagerProxy>

    <!-- One UpdatePanel wraps the whole dashboard for partial refresh -->
    <asp:UpdatePanel ID="UpMain" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <style>
  /* one wrapper per chart canvas */
  .chart-box{
    position: relative;
    width: 100%;
    height: 320px; /* pick your height */
    max-width: 100%;
    overflow: hidden;
  }
  .chart-box > canvas{
    width: 100% !important;
    height: 100% !important; /* canvas fills the fixed-height wrapper */
  }
</style>

            <!-- HOW TO USE (pinned) -->
            <div class="card sticky-action z-depth-1" style="position:sticky; top:0; z-index:100;">
                <div class="card-content">
                    <span class="card-title"><i class="material-icons left">help</i>How to use</span>
                    <p>
                        • Pick a date range (defaults to the last 7 days). Returns are treated as negative sales.<br />
                        • Filter by Shop/Register (default All). Click chips for Today/7d/30d/YTD.<br />
                        • Each chart has CSV and PDF export. Tables have pagination and search.<br />
                        • Realtime (Phase 4): auto-refresh based on the dropdown. Last updated timestamp shows in the header.<br />
                        • Predictive (Phase 5): forecast overlays and reorder suggestions update with filters.
                    </p>
                </div>
            </div>

            <!-- FILTERS -->
            <div class="row">
                <div class="col s12 m12 l12">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">tune</i>Filters</span>
                            <div class="row" style="margin-bottom:0;">
                                <div class="input-field col s12 m3">
                                    <asp:TextBox ID="TxtFrom" runat="server" CssClass="datepicker" placeholder="From (yyyy-MM-dd)"></asp:TextBox>
                                    <label class="active">From</label>
                                </div>
                                <div class="input-field col s12 m3">
                                    <asp:TextBox ID="TxtTo" runat="server" CssClass="datepicker" placeholder="To (yyyy-MM-dd)"></asp:TextBox>
                                    <label class="active">To</label>
                                </div>
                                <div class="input-field col s12 m3">
                                    <asp:DropDownList ID="DdShop" runat="server" CssClass="browser-default"></asp:DropDownList>
                                    <label class="active">Shop</label>
                                </div>
                                <div class="input-field col s12 m3">
                                    <asp:DropDownList ID="DdRegister" runat="server" CssClass="browser-default"></asp:DropDownList>
                                    <label class="active">Register</label>
                                </div>
                            </div>
                            <div class="row" style="margin-bottom:0;">
                                <div class="col s12 m6">
                                    <a id="BtnApply" runat="server" onserverclick="BtnApply_ServerClick" class="btn waves-effect waves-light">
                                        <i class="material-icons left">refresh</i> Apply
                                    </a>
                                    <a id="BtnClear" runat="server" onserverclick="BtnClear_ServerClick" class="btn-flat waves-effect">
                                        <i class="material-icons left">clear_all</i> Clear
                                    </a>
                                    <a id="ChipToday" runat="server" onserverclick="ChipToday_ServerClick" class="chip waves-effect">Today</a>
                                    <a id="Chip7" runat="server" onserverclick="Chip7_ServerClick" class="chip waves-effect">Last 7d</a>
                                    <a id="Chip30" runat="server" onserverclick="Chip30_ServerClick" class="chip waves-effect">Last 30d</a>
                                    <a id="ChipYtd" runat="server" onserverclick="ChipYtd_ServerClick" class="chip waves-effect">YTD</a>
                                </div>
                                <div class="input-field col s12 m3">
                                    <asp:DropDownList ID="DdAutoRefresh" runat="server" CssClass="browser-default" AutoPostBack="true" OnSelectedIndexChanged="DdAutoRefresh_SelectedIndexChanged">
                                        <asp:ListItem Text="No auto refresh" Value="0" />
                                        <asp:ListItem Text="Every 30s" Value="30000" />
                                        <asp:ListItem Text="Every 1 min" Value="60000" />
                                        <asp:ListItem Text="Every 5 min" Value="300000" />
                                    </asp:DropDownList>
                                </div>
                                <div class="col s12 m3 right-align">
                                    <asp:Label ID="LblLastUpdated" runat="server" CssClass="grey-text text-darken-1"></asp:Label>
                                </div>
                            </div>
                        </div>
                    </div>
                </div>
            </div>

            <!-- PHASE 1: CORE KPIs -->
            <div class="row">
                <!-- Gross Sales -->
                <div class="col s12 m6 l3">
                    <div class="card hoverable tooltipped" data-position="top" data-tooltip="Total sales before discounts and returns">
                        <div class="card-content">
                            <span class="card-title">Gross Sales</span>
                            <h5><asp:Label ID="KpiGross" runat="server" Text="0.00" /></h5>
                            <span class="green-text"><asp:Label ID="KpiGrossDelta" runat="server" Text="0%" /></span>
                        </div>
                    </div>
                </div>
                <!-- Orders -->
                <div class="col s12 m6 l3">
                    <div class="card hoverable tooltipped" data-position="top" data-tooltip="Count of receipts/orders">
                        <div class="card-content">
                            <span class="card-title">Orders</span>
                            <h5><asp:Label ID="KpiOrders" runat="server" Text="0" /></h5>
                            <span class="green-text"><asp:Label ID="KpiOrdersDelta" runat="server" Text="0%" /></span>
                        </div>
                    </div>
                </div>
                <!-- Units -->
                <div class="col s12 m6 l3">
                    <div class="card hoverable tooltipped" data-position="top" data-tooltip="Total item quantity sold">
                        <div class="card-content">
                            <span class="card-title">Units</span>
                            <h5><asp:Label ID="KpiUnits" runat="server" Text="0" /></h5>
                            <span class="green-text"><asp:Label ID="KpiUnitsDelta" runat="server" Text="0%" /></span>
                        </div>
                    </div>
                </div>
                <!-- AOV -->
                <div class="col s12 m6 l3">
                    <div class="card hoverable tooltipped" data-position="top" data-tooltip="Average order value">
                        <div class="card-content">
                            <span class="card-title">Avg Basket Size</span>
                            <h5><asp:Label ID="KpiAov" runat="server" Text="0.00" /></h5>
                            <span class="green-text"><asp:Label ID="KpiAovDelta" runat="server" Text="0%" /></span>
                        </div>
                    </div>
                </div>
            </div>

            <div class="row">
                <!-- Discount -->
                <div class="col s12 m6 l3">
                    <div class="card hoverable tooltipped" data-position="top" data-tooltip="Total discounts applied">
                        <div class="card-content">
                            <span class="card-title">Discount</span>
                            <h5><asp:Label ID="KpiDiscount" runat="server" Text="0.00" /></h5>
                            <span class="green-text"><asp:Label ID="KpiDiscountDelta" runat="server" Text="0%" /></span>
                        </div>
                    </div>
                </div>
                <!-- Tax -->
                <div class="col s12 m6 l3">
                    <div class="card hoverable tooltipped" data-position="top" data-tooltip="Total tax collected">
                        <div class="card-content">
                            <span class="card-title">Tax Collected</span>
                            <h5><asp:Label ID="KpiTax" runat="server" Text="0.00" /></h5>
                            <span class="green-text"><asp:Label ID="KpiTaxDelta" runat="server" Text="0%" /></span>
                        </div>
                    </div>
                </div>
                <!-- Net Sales -->
                <div class="col s12 m6 l3">
                    <div class="card hoverable tooltipped" data-position="top" data-tooltip="Sales after discounts (returns negative)">
                        <div class="card-content">
                            <span class="card-title">Net Sales</span>
                            <h5><asp:Label ID="KpiNetSales" runat="server" Text="0.00" /></h5>
                            <span class="green-text"><asp:Label ID="KpiNetSalesDelta" runat="server" Text="0%" /></span>
                        </div>
                    </div>
                </div>
                <!-- Returns% & Margin% -->
                <div class="col s12 m6 l3">
                    <div class="card hoverable tooltipped" data-position="top" data-tooltip="Returns as % of gross; margin based on last known cost">
                        <div class="card-content">
                            <span class="card-title">Returns % / Margin %</span>
                            <h6>Returns %: <asp:Label ID="KpiReturnsPct" runat="server" Text="0%" /></h6>
                            <span class="grey-text"><asp:Label ID="KpiReturnsDelta" runat="server" Text="" /></span>
                            <h6 style="margin-top:6px;">Margin %: <asp:Label ID="KpiMarginPct" runat="server" Text="0%" /></h6>
                            <span class="grey-text"><asp:Label ID="KpiMarginDelta" runat="server" Text="" /></span>
                        </div>
                    </div>
                </div>
            </div>

            <!-- PHASE 1 CHARTS -->
            <div class="row">
                <div class="col s12 l8">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Sales Trend</span>
                            <div class="chart-box">
                            <canvas id="cvsSalesTrend" height="120"></canvas>
                                </div>
                        </div>
                        <div class="card-action">
                            <a href="#!" class="btn-flat" onclick="exportChartCsv('cvsSalesTrend','sales-trend.csv')">CSV</a>
                            <a href="#!" class="btn-flat" onclick="exportChartPdf('cvsSalesTrend','Sales Trend')">PDF</a>
                        </div>
                    </div>
                </div>
                <div class="col s12 l4">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Payment Mix</span>
                            <div class="chart-box">
                            <canvas id="cvsPaymentMix" height="220"></canvas>
                                </div>
                        </div>
                        <div class="card-action">
                            <a href="#!" class="btn-flat" onclick="exportChartCsv('cvsPaymentMix','payment-mix.csv')">CSV</a>
                            <a href="#!" class="btn-flat" onclick="exportChartPdf('cvsPaymentMix','Payment Mix')">PDF</a>
                        </div>
                    </div>
                </div>
            </div>

            <!-- PHASE 1 TABLES -->
            <div class="row">
                <div class="col s12 l6">
                    <div class="card">
                        <div class="card-content">
                            <div class="row" style="margin-bottom:0;">
                                <div class="col s12">
                                    <span class="card-title">Top Items</span>
                                </div>
                            </div>
                            <div class="row" style="margin-bottom:0;">
                                <div class="input-field col s8">
                                    <asp:TextBox ID="TxtSearchItems" runat="server" AutoPostBack="true" OnTextChanged="TxtSearchItems_TextChanged" placeholder="Search items..."></asp:TextBox>
                                </div>
                                <div class="col s4 right-align">
                                    <asp:Button ID="BtnExportTopItems" runat="server" CssClass="btn-flat" Text="Export CSV" OnClick="BtnExportTopItems_Click" />
                                </div>
                            </div>
                            <asp:GridView ID="GvTopItems" runat="server" CssClass="striped highlight responsive-table"
                                AllowPaging="true" PageSize="10" AutoGenerateColumns="true"
                                OnPageIndexChanging="GvTopItems_PageIndexChanging">
                            </asp:GridView>
                        </div>
                    </div>
                </div>
                <div class="col s12 l6">
                    <div class="card">
                        <div class="card-content">
                            <div class="row" style="margin-bottom:0;">
                                <div class="col s12">
                                    <span class="card-title">Top Customers</span>
                                </div>
                            </div>
                            <div class="row" style="margin-bottom:0;">
                                <div class="input-field col s8">
                                    <asp:TextBox ID="TxtSearchCustomers" runat="server" AutoPostBack="true" OnTextChanged="TxtSearchCustomers_TextChanged" placeholder="Search customers..."></asp:TextBox>
                                </div>
                                <div class="col s4 right-align">
                                    <asp:Button ID="BtnExportTopCustomers" runat="server" CssClass="btn-flat" Text="Export CSV" OnClick="BtnExportTopCustomers_Click" />
                                </div>
                            </div>
                            <asp:GridView ID="GvTopCustomers" runat="server" CssClass="striped highlight responsive-table"
                                AllowPaging="true" PageSize="10" AutoGenerateColumns="true"
                                OnPageIndexChanging="GvTopCustomers_PageIndexChanging">
                            </asp:GridView>
                        </div>
                    </div>
                </div>
            </div>

            <!-- PHASE 2 -->
            <div class="row">
                <div class="col s12 l4">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Sales by Category</span>
                            <div class="chart-box">
                            <canvas id="cvsSalesByCategory" height="220"></canvas>
                                </div>
                        </div>
                        <div class="card-action">
                            <a href="#!" class="btn-flat" onclick="exportChartCsv('cvsSalesByCategory','sales-by-category.csv')">CSV</a>
                            <a href="#!" class="btn-flat" onclick="exportChartPdf('cvsSalesByCategory','Sales by Category')">PDF</a>
                        </div>
                    </div>
                </div>
                <div class="col s12 l4">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Cashier Leaderboard</span>
                            <div class="chart-box">
                            <canvas id="cvsCashierBoard" height="220"></canvas>
                                </div>
                        </div>
                        <div class="card-action">
                            <a href="#!" class="btn-flat" onclick="exportChartCsv('cvsCashierBoard','cashier-leaderboard.csv')">CSV</a>
                            <a href="#!" class="btn-flat" onclick="exportChartPdf('cvsCashierBoard','Cashier Leaderboard')">PDF</a>
                        </div>
                    </div>
                </div>
                <div class="col s12 l4">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Basket Composition</span>
                            <div class="chart-box">
                            <canvas id="cvsBasketComposition" height="220"></canvas>
                                </div>
                        </div>
                        <div class="card-action">
                            <a href="#!" class="btn-flat" onclick="exportChartCsv('cvsBasketComposition','basket-composition.csv')">CSV</a>
                            <a href="#!" class="btn-flat" onclick="exportChartPdf('cvsBasketComposition','Basket Composition')">PDF</a>
                        </div>
                    </div>
                </div>
            </div>

            <!-- Net vs Gross & Returns Trend -->
            <div class="row">
                <div class="col s12 l6">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Net vs Gross</span>
                            <div class="chart-box">
                            <canvas id="cvsNetVsGross" height="140"></canvas>
                                </div>
                        </div>
                        <div class="card-action">
                            <a href="#!" class="btn-flat" onclick="exportChartCsv('cvsNetVsGross','net-vs-gross.csv')">CSV</a>
                            <a href="#!" class="btn-flat" onclick="exportChartPdf('cvsNetVsGross','Net vs Gross')">PDF</a>
                        </div>
                    </div>
                </div>
                <div class="col s12 l6">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Returns Trend</span>
                            <div class="chart-box">
                            <canvas id="cvsReturnsTrend" height="140"></canvas>
                                </div>
                        </div>
                        <div class="card-action">
                            <a href="#!" class="btn-flat" onclick="exportChartCsv('cvsReturnsTrend','returns-trend.csv')">CSV</a>
                            <a href="#!" class="btn-flat" onclick="exportChartPdf('cvsReturnsTrend','Returns Trend')">PDF</a>
                        </div>
                    </div>
                </div>
            </div>

            <!-- Extended Recent Returns -->
            <div class="row">
                <div class="col s12">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Recent Returns</span>
                            <asp:GridView ID="GvRecentReturns" runat="server" CssClass="striped highlight responsive-table"
                                AllowPaging="true" PageSize="10" AutoGenerateColumns="true"
                                OnPageIndexChanging="GvRecentReturns_PageIndexChanging">
                            </asp:GridView>
                        </div>
                    </div>
                </div>
            </div>

            <!-- PHASE 3 – Supplier & Stock -->
            <div class="row">
                <!-- Supplier KPIs -->
                <div class="col s12 m6">
                    <div class="card hoverable tooltipped" data-position="top" data-tooltip="Percentage of lines delivered in-full & on-time">
                        <div class="card-content">
                            <span class="card-title">Supplier Fill Rate</span>
                            <h5><asp:Label ID="KpiSupplierFillRate" runat="server" Text="0%" /></h5>
                        </div>
                    </div>
                </div>
                <div class="col s12 m6">
                    <div class="card hoverable tooltipped" data-position="top" data-tooltip="Average time from PO to receipt">
                        <div class="card-content">
                            <span class="card-title">Avg Supplier Lead Time</span>
                            <h5><asp:Label ID="KpiAvgLeadTime" runat="server" Text="0 days" /></h5>
                        </div>
                    </div>
                </div>
            </div>

            <div class="row">
                <!-- Supplier Performance -->
                <div class="col s12 l6">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Supplier Performance</span>
                            <div class="chart-box">
                            <canvas id="cvsSupplierPerf" height="160"></canvas>
                                </div>
                        </div>
                        <div class="card-action">
                            <a href="#!" class="btn-flat" onclick="exportChartCsv('cvsSupplierPerf','supplier-performance.csv')">CSV</a>
                            <a href="#!" class="btn-flat" onclick="exportChartPdf('cvsSupplierPerf','Supplier Performance')">PDF</a>
                        </div>
                    </div>
                </div>

                <!-- Stock Aging / Heatmap-ish bars -->
                <div class="col s12 l6">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Stock Aging</span>
                            <div class="chart-box">
                            <canvas id="cvsStockAging" height="160"></canvas>
                                </div>
                        </div>
                        <div class="card-action">
                            <a href="#!" class="btn-flat" onclick="exportChartCsv('cvsStockAging','stock-aging.csv')">CSV</a>
                            <a href="#!" class="btn-flat" onclick="exportChartPdf('cvsStockAging','Stock Aging')">PDF</a>
                        </div>
                    </div>
                </div>
            </div>

            <!-- Low Stock & Supplier Grid -->
            <div class="row">
                <div class="col s12 l6">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Low Stock Alerts</span>
                            <asp:GridView ID="GvLowStock" runat="server" CssClass="striped highlight responsive-table"
                                AllowPaging="true" PageSize="10" AutoGenerateColumns="true">
                            </asp:GridView>
                        </div>
                    </div>
                </div>
                <div class="col s12 l6">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Supplier Performance Grid</span>
                            <asp:GridView ID="GvSupplierPerf" runat="server" CssClass="striped highlight responsive-table"
                                AllowPaging="true" PageSize="10" AutoGenerateColumns="true">
                            </asp:GridView>
                        </div>
                    </div>
                </div>
            </div>

            <!-- Category Contribution -->
            <div class="row">
                <div class="col s12">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Category Contribution %</span>
                            <div class="chart-box">
                            <canvas id="cvsCategoryContribution" height="120"></canvas>
                                </div>
                        </div>
                        <div class="card-action">
                            <a href="#!" class="btn-flat" onclick="exportChartCsv('cvsCategoryContribution','category-contribution.csv')">CSV</a>
                            <a href="#!" class="btn-flat" onclick="exportChartPdf('cvsCategoryContribution','Category Contribution %')">PDF</a>
                        </div>
                    </div>
                </div>
            </div>

            <!-- PHASE 4 – Realtime -->
            <div class="row">
                <div class="col s12 m6">
                    <div class="card hoverable">
                        <div class="card-content">
                            <span class="card-title">Active Shifts</span>
                            <h5><asp:Label ID="KpiActiveShifts" runat="server" Text="0" /></h5>
                        </div>
                    </div>
                </div>
                <div class="col s12 m6">
                    <div class="card hoverable">
                        <div class="card-content">
                            <span class="card-title">Current Till Balance</span>
                            <h5><asp:Label ID="KpiTillBalance" runat="server" Text="0.00" /></h5>
                        </div>
                    </div>
                </div>
            </div>

            <div class="row">
                <!-- Live Sales Feed -->
                <div class="col s12 l6">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Live Sales Feed</span>
                            <asp:GridView ID="GvLiveSales" runat="server" CssClass="striped highlight responsive-table"
                                AllowPaging="false" AutoGenerateColumns="true">
                            </asp:GridView>
                        </div>
                    </div>
                </div>
                <!-- Shift Activity + Hourly live -->
                <div class="col s12 l6">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Shift Activity</span>
                            <div class="chart-box">
                            <canvas id="cvsShiftActivity" height="120"></canvas>
                                </div>
                        </div>
                        <div class="card-content">
                            <span class="card-title" style="margin-top:20px;">Hourly Live Sales</span>
                            <div class="chart-box">
                            <canvas id="cvsHourlyLive" height="120"></canvas>
                                </div>
                        </div>
                        <div class="card-action">
                            <a href="#!" class="btn-flat" onclick="exportChartCsv('cvsShiftActivity','shift-activity.csv')">CSV</a>
                            <a href="#!" class="btn-flat" onclick="exportChartPdf('cvsShiftActivity','Shift Activity')">PDF</a>
                            <a href="#!" class="btn-flat" onclick="exportChartCsv('cvsHourlyLive','hourly-live-sales.csv')">CSV</a>
                            <a href="#!" class="btn-flat" onclick="exportChartPdf('cvsHourlyLive','Hourly Live Sales')">PDF</a>
                        </div>
                    </div>
                </div>
            </div>

            <!-- PHASE 5 – Predictive -->
            <div class="row">
                <div class="col s12 m6">
                    <div class="card hoverable tooltipped" data-position="top" data-tooltip="Model forecast for next 7 days">
                        <div class="card-content">
                            <span class="card-title">Predicted Sales (Next 7 days)</span>
                            <h5><asp:Label ID="KpiPredictedSales" runat="server" Text="0.00" /></h5>
                        </div>
                    </div>
                </div>
                <div class="col s12 m6">
                    <div class="card hoverable tooltipped" data-position="top" data-tooltip="Likely best sellers next week">
                        <div class="card-content">
                            <span class="card-title">Predicted Top Items</span>
                            <asp:BulletedList ID="BlPredictedTopItems" runat="server" CssClass="browser-default"></asp:BulletedList>
                        </div>
                    </div>
                </div>
            </div>

            <div class="row">
                <!-- Predictive Trend -->
                <div class="col s12 l8">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Predictive Sales Trend</span>
                            <div class="chart-box">
                            <canvas id="cvsPredictiveTrend" ></canvas>
                                </div>
                        </div>
                        <div class="card-action">
                            <a href="#!" class="btn-flat" onclick="exportChartCsv('cvsPredictiveTrend','predictive-trend.csv')">CSV</a>
                            <a href="#!" class="btn-flat" onclick="exportChartPdf('cvsPredictiveTrend','Predictive Sales Trend')">PDF</a>
                        </div>
                    </div>
                </div>
                <!-- Predicted Category Demand -->
                <div class="col s12 l4">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Predicted Demand per Category</span>
                            <div class="chart-box">
                            <canvas id="cvsPredictedCategory" height="220"></canvas>
                                </div>
                        </div>
                        <div class="card-action">
                            <a href="#!" class="btn-flat" onclick="exportChartCsv('cvsPredictedCategory','predicted-category.csv')">CSV</a>
                            <a href="#!" class="btn-flat" onclick="exportChartPdf('cvsPredictedCategory','Predicted Demand per Category')">PDF</a>
                        </div>
                    </div>
                </div>
            </div>

            <!-- CLV & Reorder -->
            <div class="row">
                <div class="col s12 l6">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Customer Lifetime Value Distribution</span>
                            <div class="chart-box">
                            <canvas id="cvsClvDistribution" height="140"></canvas>
                                </div>
                        </div>
                        <div class="card-action">
                            <a href="#!" class="btn-flat" onclick="exportChartCsv('cvsClvDistribution','clv-distribution.csv')">CSV</a>
                            <a href="#!" class="btn-flat" onclick="exportChartPdf('cvsClvDistribution','CLV Distribution')">PDF</a>
                        </div>
                    </div>
                </div>
                <div class="col s12 l6">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">Forecasted Reorder List</span>
                            <asp:GridView ID="GvForecastReorder" runat="server" CssClass="striped highlight responsive-table"
                                AllowPaging="true" PageSize="10" AutoGenerateColumns="true">
                            </asp:GridView>
                        </div>
                    </div>
                </div>
            </div>

            <!-- HIDDEN FIELDS (JSON for all charts) -->
            <asp:HiddenField ID="HidSalesTrendJson" runat="server" />
            <asp:HiddenField ID="HidPaymentMixJson" runat="server" />
            <asp:HiddenField ID="HidSalesByCategoryJson" runat="server" />
            <asp:HiddenField ID="HidCashierBoardJson" runat="server" />
            <asp:HiddenField ID="HidBasketCompositionJson" runat="server" />
            <asp:HiddenField ID="HidNetVsGrossJson" runat="server" />
            <asp:HiddenField ID="HidReturnsTrendJson" runat="server" />
            <asp:HiddenField ID="HidSupplierPerfJson" runat="server" />
            <asp:HiddenField ID="HidStockAgingJson" runat="server" />
            <asp:HiddenField ID="HidCategoryContributionJson" runat="server" />
            <asp:HiddenField ID="HidShiftActivityJson" runat="server" />
            <asp:HiddenField ID="HidHourlySalesJson" runat="server" />
            <asp:HiddenField ID="HidPredictiveTrendJson" runat="server" />
            <asp:HiddenField ID="HidPredictedCategoryJson" runat="server" />
            <asp:HiddenField ID="HidClvDistJson" runat="server" />

            <!-- Timer for realtime auto refresh (interval is set in code-behind) -->
            <asp:Timer ID="RefreshTimer" runat="server" Enabled="false" Interval="60000" OnTick="RefreshTimer_Tick" />

        </ContentTemplate>
        <Triggers>
          
            <asp:AsyncPostBackTrigger ControlID="BtnApply" EventName="ServerClick" />
            <asp:AsyncPostBackTrigger ControlID="BtnClear" EventName="ServerClick" />
            <asp:AsyncPostBackTrigger ControlID="ChipToday" EventName="ServerClick" />
            <asp:AsyncPostBackTrigger ControlID="Chip7" EventName="ServerClick" />
            <asp:AsyncPostBackTrigger ControlID="Chip30" EventName="ServerClick" />
            <asp:AsyncPostBackTrigger ControlID="ChipYtd" EventName="ServerClick" />
            <asp:AsyncPostBackTrigger ControlID="DdAutoRefresh" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="RefreshTimer" EventName="Tick" />
            <asp:AsyncPostBackTrigger ControlID="TxtSearchItems" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="TxtSearchCustomers" EventName="TextChanged" />
        </Triggers>
    </asp:UpdatePanel>

    <!-- Inline JS: parsing, Chart.js builders, Materialize helpers, CSV/PDF exports -->
    <style>
  /* Wrap each <canvas> in this to lock height */
  .chart-box{
    position: relative;
    width: 100%;
    height: 320px;      /* adjust per section if needed */
    max-width: 100%;
    overflow: hidden;
  }
  .chart-box > canvas{
    width: 100% !important;
    height: 100% !important;  /* canvas fills the fixed-height box */
  }
</style>

<script type="text/javascript">
    // ---- Utilities ----
    function initMaterialize() {
        if (window.M && M.AutoInit) M.AutoInit();
    }
    function Toast(msg) {
        if (window.M && M.toast) M.toast({ html: msg, displayLength: 2500 });
        else alert(msg);
    }
    function parseJsonField(id) {
        try {
            var el = document.getElementById(id);
            if (!el || !el.value) return null;
            return JSON.parse(el.value);
        } catch (e) {
            console.error("Failed parsing " + id, e);
            Toast("Sorry — a chart failed to load.");
            return null;
        }
    }

    // ---- Single global cache for Chart instances ----
    var charts = {};
    function ensureDestroy(id) {
        try { if (charts[id]) { charts[id].destroy(); charts[id] = null; } } catch (e) { }
    }

    // ---- Rebuild all charts from HiddenField JSON ----
    function rebuildCharts() {
        // Sales Trend
        (function () {
            var payload = parseJsonField('<%=HidSalesTrendJson.ClientID%>');
          var id = 'cvsSalesTrend'; ensureDestroy(id);
          if (payload) charts[id] = new Chart(document.getElementById(id), {
              type: 'line',
              data: { labels: payload.labels || [], datasets: payload.datasets || [] },
              options: { responsive: true, maintainAspectRatio: false, interaction: { mode: 'index', intersect: false } }
          });
      }());

      // Payment Mix
      (function () {
          var payload = parseJsonField('<%=HidPaymentMixJson.ClientID%>');
          var id = 'cvsPaymentMix'; ensureDestroy(id);
          if (payload) charts[id] = new Chart(document.getElementById(id), {
              type: 'doughnut',
              data: { labels: payload.labels || [], datasets: payload.datasets || [] },
              options: { responsive: true, maintainAspectRatio: false, plugins: { legend: { position: 'bottom' } } }
          });
      }());

      // Sales by Category
      (function () {
          var payload = parseJsonField('<%=HidSalesByCategoryJson.ClientID%>');
          var id = 'cvsSalesByCategory'; ensureDestroy(id);
          if (payload) charts[id] = new Chart(document.getElementById(id), {
              type: 'bar',
              data: { labels: payload.labels || [], datasets: payload.datasets || [] },
              options: { responsive: true, maintainAspectRatio: false }
          });
      }());

      // Cashier Leaderboard
      (function () {
          var payload = parseJsonField('<%=HidCashierBoardJson.ClientID%>');
          var id = 'cvsCashierBoard'; ensureDestroy(id);
          if (payload) charts[id] = new Chart(document.getElementById(id), {
              type: 'bar',
              data: { labels: payload.labels || [], datasets: payload.datasets || [] },
              options: { responsive: true, maintainAspectRatio: false }
          });
      }());

      // Basket Composition
      (function () {
          var payload = parseJsonField('<%=HidBasketCompositionJson.ClientID%>');
          var id = 'cvsBasketComposition'; ensureDestroy(id);
          if (payload) charts[id] = new Chart(document.getElementById(id), {
              type: 'doughnut',
              data: { labels: payload.labels || [], datasets: payload.datasets || [] },
              options: { responsive: true, maintainAspectRatio: false, plugins: { legend: { position: 'bottom' } } }
          });
      }());

      // Net vs Gross
      (function () {
          var payload = parseJsonField('<%=HidNetVsGrossJson.ClientID%>');
          var id = 'cvsNetVsGross'; ensureDestroy(id);
          if (payload) charts[id] = new Chart(document.getElementById(id), {
              type: 'line',
              data: { labels: payload.labels || [], datasets: payload.datasets || [] },
              options: { responsive: true, maintainAspectRatio: false }
          });
      }());

      // Returns Trend
      (function () {
          var payload = parseJsonField('<%=HidReturnsTrendJson.ClientID%>');
      var id = 'cvsReturnsTrend'; ensureDestroy(id);
      if (payload) charts[id] = new Chart(document.getElementById(id), {
        type: 'line',
        data: { labels: payload.labels || [], datasets: payload.datasets || [] },
        options: { responsive: true, maintainAspectRatio: false }
      });
    }());

    // Supplier Performance
    (function () {
      var payload = parseJsonField('<%=HidSupplierPerfJson.ClientID%>');
      var id = 'cvsSupplierPerf'; ensureDestroy(id);
      if (payload) charts[id] = new Chart(document.getElementById(id), {
        type: 'bar',
        data: { labels: payload.labels || [], datasets: payload.datasets || [] },
        options: { responsive: true, maintainAspectRatio: false }
      });
    }());

    // Stock Aging
    (function () {
      var payload = parseJsonField('<%=HidStockAgingJson.ClientID%>');
      var id = 'cvsStockAging'; ensureDestroy(id);
      if (payload) charts[id] = new Chart(document.getElementById(id), {
        type: 'bar',
        data: { labels: payload.labels || [], datasets: payload.datasets || [] },
        options: { responsive: true, maintainAspectRatio: false }
      });
    }());

    // Category Contribution
    (function () {
      var payload = parseJsonField('<%=HidCategoryContributionJson.ClientID%>');
      var id = 'cvsCategoryContribution'; ensureDestroy(id);
      if (payload) charts[id] = new Chart(document.getElementById(id), {
        type: 'bar',
        data: { labels: payload.labels || [], datasets: payload.datasets || [] },
        options: { responsive: true, maintainAspectRatio: false }
      });
    }());

    // Shift Activity
    (function () {
      var payload = parseJsonField('<%=HidShiftActivityJson.ClientID%>');
      var id = 'cvsShiftActivity'; ensureDestroy(id);
      if (payload) charts[id] = new Chart(document.getElementById(id), {
        type: 'line',
        data: { labels: payload.labels || [], datasets: payload.datasets || [] },
        options: { responsive: true, maintainAspectRatio: false }
      });
    }());

    // Hourly Live Sales
    (function () {
      var payload = parseJsonField('<%=HidHourlySalesJson.ClientID%>');
      var id = 'cvsHourlyLive'; ensureDestroy(id);
      if (payload) charts[id] = new Chart(document.getElementById(id), {
        type: 'bar',
        data: { labels: payload.labels || [], datasets: payload.datasets || [] },
        options: { responsive: true, maintainAspectRatio: false }
      });
    }());

    // Predictive Trend
    (function () {
      var payload = parseJsonField('<%=HidPredictiveTrendJson.ClientID%>');
      var id = 'cvsPredictiveTrend'; ensureDestroy(id);
      if (payload) charts[id] = new Chart(document.getElementById(id), {
        type: 'line',
        data: { labels: payload.labels || [], datasets: payload.datasets || [] },
        options: { responsive: true, maintainAspectRatio: false, plugins:{ legend:{ position:'bottom' } } }
      });
    }());

    // CLV Distribution
    (function () {
      var payload = parseJsonField('<%=HidClvDistJson.ClientID%>');
            var id = 'cvsClvDistribution'; ensureDestroy(id);
            if (payload) charts[id] = new Chart(document.getElementById(id), {
                type: 'bar',
                data: { labels: payload.labels || [], datasets: payload.datasets || [] },
                options: { responsive: true, maintainAspectRatio: false }
            });
        }());
    }

    // ---- Hook into async postbacks safely ----
    (function wireup() {
        var prm = window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager ? Sys.WebForms.PageRequestManager.getInstance() : null;
        if (prm && prm.add_endRequest) {
            prm.add_endRequest(function () { rebuildCharts(); initMaterialize(); });
        }
        document.addEventListener('DOMContentLoaded', function () {
            rebuildCharts();
            initMaterialize();
        });
    }());
</script>
</asp:Content>
    

