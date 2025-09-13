<%@ Page Title="Receipt" Language="C#" AutoEventWireup="true" CodeBehind="Receipt.aspx.cs" Inherits="BoutiquePOS.Web.Receipt" %>
<!DOCTYPE html>
<html>
<head runat="server">
    <meta charset="utf-8" />
    <title>Receipt</title>
    <style>
        <%-- Width adapts to paper size --%>
        html, body { background:#fff; }
        .ticket {
            width: <%= PaperWidthMm %>mm;
            padding: 6px 6px 12px 6px;
            font-family: "Consolas", "Courier New", monospace;
            font-size: 12px;
            line-height: 1.25;
            color: #000;
        }
        .center { text-align: center; }
        .right { text-align: right; }
        .bold { font-weight: 700; }
        .logo { max-width: 100%; height: auto; margin: 4px 0 6px 0; }
        .hr { border-top: 1px dashed #000; margin: 6px 0; }
        .kv { display:flex; justify-content:space-between; }
        .mt { margin-top: 6px; }
        .small { font-size: 11px; }
        @page { size: auto; margin: 0; } /* remove default margins for thermal */
        @media print {
            .no-print { display:none !important; }
        }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <div class="ticket">
            <div class="center">
                <asp:Image ID="ImgLogo" runat="server" CssClass="logo" Visible="false" />
                <div class="bold"><asp:Literal ID="LHeader1" runat="server" /></div>
                <div><asp:Literal ID="LHeader2" runat="server" /></div>
                <div class="small"><asp:Literal ID="LAddr" runat="server" /></div>
                <div class="small"><asp:Literal ID="LPhone" runat="server" /></div>
            </div>

            <div class="hr"></div>
            <div class="kv small"><span>Doc</span><span><asp:Literal ID="LDoc" runat="server" /></span></div>
            <div class="kv small"><span>Date</span><span><asp:Literal ID="LDate" runat="server" /></span></div>
            <div class="kv small"><span>Cashier</span><span><asp:Literal ID="LCashier" runat="server" /></span></div>
            <div class="hr"></div>

            <asp:Repeater ID="RptLines" runat="server">
                <ItemTemplate>
                    <div>
                        <%# Eval("Name") %>
                    </div>
                    <div class="kv">
                        <span class="small"><%# Eval("Qty","{0:n2}") %> x <%# Eval("UnitPriceFmt") %></span>
                        <span><%# Eval("LineTotalFmt") %></span>
                    </div>
                    <asp:PlaceHolder runat="server" Visible='<%# (decimal)Eval("Discount") > 0 %>'>
                        <div class="kv small"><span>Discount</span><span>- <%# Eval("DiscountFmt") %></span></div>
                    </asp:PlaceHolder>
                </ItemTemplate>
            </asp:Repeater>

            <div class="hr"></div>
            <div class="kv"><span>Subtotal</span><span class="bold"><asp:Literal ID="LSub" runat="server" /></span></div>
            <div class="kv"><span>Discount</span><span class="bold">- <asp:Literal ID="LDisc" runat="server" /></span></div>
            <div class="kv"><span>Tax</span><span class="bold"><asp:Literal ID="LTax" runat="server" /></span></div>
            <div class="kv bold"><span>Total</span><span><asp:Literal ID="LTotal" runat="server" /></span></div>
            <div class="kv"><span>Paid</span><span><asp:Literal ID="LPaid" runat="server" /></span></div>
            <div class="kv"><span>Change</span><span><asp:Literal ID="LChange" runat="server" /></span></div>

            <div class="hr"></div>
            <div class="center small">
                <asp:Literal ID="LFooter1" runat="server" /><br />
                <asp:Literal ID="LFooter2" runat="server" /><br />
                <asp:Literal ID="LFooter3" runat="server" />
            </div>
        </div>

        <div class="center no-print" style="margin-top:8px;">
            <button type="button" onclick="window.print()" class="btn">Print</button>
        </div>
    </form>
</body>
</html>
