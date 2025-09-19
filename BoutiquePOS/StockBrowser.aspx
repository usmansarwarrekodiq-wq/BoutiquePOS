<%@ Page Title="Stock Browser" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="StockBrowser.aspx.cs" Inherits="BoutiquePOS.StockBrowserPage" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        /* Fix Materialize icon/label overlap in WebForms */
        .input-field i.prefix { top: .75rem; }
        .val-msg { margin-left: 3rem; }
        .responsive-table-wrapper { overflow-x: auto; }
        .filters .col { margin-bottom: 0.5rem; }
        .chip-low { background: #fff3e0; }   /* orange lighten */
        .chip-neg { background: #ffebee; }   /* red lighten */
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />

    <asp:UpdatePanel ID="UP" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <div class="row">
                <div class="col s12">
                    <h5><i class="material-icons left">inventory_2</i>Stock Browser</h5>
                    <span class="grey-text text-darken-1">
                        Filter on-hand vs reserved by shop/product; select a row to see stock transactions.
                    </span>
                </div>
            </div>

            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text val-msg" />

            <!-- Filters -->
            <div class="row card filters">
                <div class="card-content">
                    <div class="row">
                        <!-- Shop -->
                        <div class="input-field col s12 m3">
                            <i class="material-icons prefix">store</i>
                            <asp:DropDownList ID="DdlShop" runat="server" CssClass="browser-default" AutoPostBack="false"></asp:DropDownList>
                            <label class="active">Shop</label>
                        </div>

                        <!-- Search text -->
                        <div class="input-field col s12 m4">
                            <i class="material-icons prefix">search</i>
                            <asp:TextBox ID="TxtSearch" runat="server" />
                            <label for="TxtSearch">Search by Product/SKU/Variant/Barcode</label>
                        </div>

                        <!-- Low stock only -->
                        <div class="input-field col s12 m3">
                            <label style="top:-16px;position:relative" class="active">Low stock / negatives</label>
                            <div class="switch">
                                <label>
                                    <span class="grey-text">Off</span>
                                    <asp:CheckBox ID="ChkLowOnly" runat="server" />
                                    <span class="lever"></span>
                                    <span class="grey-text">On</span>
                                </label>
                            </div>
                            <div class="input-field" style="margin-top:6px">
                                <asp:TextBox ID="TxtLowThreshold" runat="server" Text="5" TextMode="Number" />
                                <label for="TxtLowThreshold">Low threshold (<=)</label>
                            </div>
                        </div>

                        <!-- Buttons -->
                        <div class="col s12 m2" style="margin-top:22px">
                            <asp:Button ID="BtnApply" runat="server" CssClass="btn" Text="Apply" OnClick="BtnApply_Click" />
                            <asp:Button ID="BtnClear" runat="server" CssClass="btn grey lighten-1" Text="Clear" OnClick="BtnClear_Click" />
                        </div>
                    </div>
                </div>
            </div>

            <!-- Main grid -->
            <div class="row">
                <div class="col s12">
                    <div class="card">
                        <div class="card-content">
                            <div class="responsive-table-wrapper">
                                <asp:GridView ID="GVStock" runat="server" CssClass="striped responsive-table"
                                    AutoGenerateColumns="false" AllowPaging="true" PageSize="20"
                                    DataKeyNames="ShopId,VariantId"
                                    OnPageIndexChanging="GVStock_PageIndexChanging"
                                    OnRowCommand="GVStock_RowCommand">
                                    <Columns>
                                        <asp:ButtonField CommandName="select" Text="view" HeaderText="Txn" />
                                        <asp:BoundField DataField="ShopLabel" HeaderText="Shop" />
                                        <asp:BoundField DataField="ProductName" HeaderText="Product" />
                                        <asp:BoundField DataField="SKU" HeaderText="SKU" />
                                        <asp:BoundField DataField="VariantSku" HeaderText="Variant SKU" />
                                        <asp:BoundField DataField="Barcode" HeaderText="Barcode" />
                                        <asp:BoundField DataField="OnHand" HeaderText="OnHand" />
                                        <asp:BoundField DataField="Reserved" HeaderText="Reserved" />
                                        <asp:BoundField DataField="Available" HeaderText="Available" />
                                        <asp:BoundField DataField="Status" HeaderText="Status" />
                                    </Columns>
                                </asp:GridView>
                            </div>
                            <small class="grey-text">Data from dbo.Stock; product/variant/shop labels joined live. Available = OnHand - Reserved.</small>
                        </div>
                    </div>
                </div>
            </div>

            <!-- Transactions drill-down -->
            <asp:Panel ID="PnlTxn" runat="server" Visible="false">
                <div class="row card">
                    <div class="card-content">
                        <span class="card-title"><i class="material-icons left">receipt_long</i>Stock Transactions</span>
                        <div class="row">
                            <div class="input-field col s12 m3">
                                <i class="material-icons prefix">event</i>
                                <asp:TextBox ID="TxtFrom" runat="server" placeholder="YYYY-MM-DD" />
                                <label for="TxtFrom">From (UTC)</label>
                            </div>
                            <div class="input-field col s12 m3">
                                <i class="material-icons prefix">event</i>
                                <asp:TextBox ID="TxtTo" runat="server" placeholder="YYYY-MM-DD" />
                                <label for="TxtTo">To (UTC)</label>
                            </div>
                            <div class="input-field col s12 m3">
                                <i class="material-icons prefix">label</i>
                                <asp:TextBox ID="TxtTxnType" runat="server" />
                                <label for="TxtTxnType">Txn Type (optional)</label>
                            </div>
                            <div class="col s12 m3" style="margin-top:22px">
                                <asp:Button ID="BtnTxnRefresh" runat="server" CssClass="btn" Text="Refresh" OnClick="BtnTxnRefresh_OnClick" />
                            </div>
                        </div>

                        <div class="responsive-table-wrapper">
                            <asp:GridView ID="GVTxn" runat="server" CssClass="striped responsive-table"
                                AutoGenerateColumns="false" AllowPaging="true" PageSize="20"
                                OnPageIndexChanging="GVTxn_PageIndexChanging">
                                <Columns>
                                    <asp:BoundField DataField="CreatedAtUtc" HeaderText="Created (UTC)" />
                                    <asp:BoundField DataField="TxnType" HeaderText="Type" />
                                    <asp:BoundField DataField="QtyDelta" HeaderText="Qty Δ" />
                                    <asp:BoundField DataField="UnitCost" HeaderText="Unit Cost" />
                                    <asp:BoundField DataField="UnitPrice" HeaderText="Unit Price" />
                                    <asp:BoundField DataField="RefTable" HeaderText="Ref Table" />
                                    <asp:BoundField DataField="RefId" HeaderText="Ref Id" />
                                    <asp:BoundField DataField="Notes" HeaderText="Notes" />
                                    <asp:BoundField DataField="CreatedByUser" HeaderText="By" />
                                </Columns>
                            </asp:GridView>
                        </div>

                        <asp:HiddenField ID="HfShopId" runat="server" />
                        <asp:HiddenField ID="HfVariantId" runat="server" />
                        <div class="grey-text" style="margin-top:6px">Source: dbo.StockTxn (ShopId + VariantId). </div>
                    </div>
                </div>
            </asp:Panel>

        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
