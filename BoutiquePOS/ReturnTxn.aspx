<%@ Page Title="Return Transactions" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="ReturnTxn.aspx.cs" Inherits="BoutiquePOS.ReturnTxnPage" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        /* Fix Materialize icon/label overlap in WebForms */
        .input-field i.prefix { top:.75rem; }
        .val-msg { margin-left:3rem; }
        .responsive-table-wrapper { overflow-x:auto; }
        .filters .col { margin-bottom: .5rem; }
        .badge { border-radius:12px; padding:2px 8px; }
        .badge-open { background:#e3f2fd; }
        .badge-completed { background:#e8f5e9; }
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />

    <asp:UpdatePanel ID="UP" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <div class="row">
                <div class="col s12">
                    <h5><i class="material-icons left">assignment_return</i>Return Transactions</h5>
                    <span class="grey-text text-darken-1">Read-only list of return sales with drill-down lines & stock transactions.</span>
                </div>
            </div>

            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text val-msg" />

            <!-- Filters -->
            <div class="row card filters">
                <div class="card-content">
                    <div class="row">
                        <div class="input-field col s12 m3">
                            <i class="material-icons prefix">store</i>
                            <asp:DropDownList ID="DdlShop" runat="server" CssClass="browser-default"></asp:DropDownList>
                            <label class="active">Shop (optional)</label>
                        </div>

                        <div class="input-field col s12 m3">
                            <i class="material-icons prefix">person</i>
                            <asp:TextBox ID="TxtCustomer" runat="server" />
                            <label for="TxtCustomer">Customer (name/phone/email)</label>
                        </div>

                        <div class="input-field col s6 m2">
                            <i class="material-icons prefix">event</i>
                            <asp:TextBox ID="TxtFrom" runat="server" placeholder="YYYY-MM-DD" />
                            <label for="TxtFrom">From (UTC)</label>
                        </div>

                        <div class="input-field col s6 m2">
                            <i class="material-icons prefix">event</i>
                            <asp:TextBox ID="TxtTo" runat="server" placeholder="YYYY-MM-DD" />
                            <label for="TxtTo">To (UTC)</label>
                        </div>

                        <div class="input-field col s12 m2">
                            <i class="material-icons prefix">receipt</i>
                            <asp:TextBox ID="TxtDocNo" runat="server" />
                            <label for="TxtDocNo">Doc No (optional)</label>
                        </div>

                        <div class="col s12" style="margin-top:6px">
                            <asp:Button ID="BtnApply" runat="server" CssClass="btn" Text="Apply Filters" OnClick="BtnApply_Click" />
                            <asp:Button ID="BtnClear" runat="server" CssClass="btn grey lighten-1" Text="Clear" OnClick="BtnClear_Click" />
                        </div>
                    </div>
                </div>
            </div>

            <!-- Returns Grid -->
            <div class="row">
                <div class="col s12">
                    <div class="card">
                        <div class="card-content">
                            <div class="responsive-table-wrapper">
                                <asp:GridView ID="GV" runat="server" CssClass="striped responsive-table"
                                    AutoGenerateColumns="false" AllowPaging="true" PageSize="20"
                                    OnPageIndexChanging="GV_PageIndexChanging"
                                    OnRowCommand="GV_RowCommand"
                                    DataKeyNames="SaleId,ShopId">
                                    <Columns>
                                        <asp:ButtonField CommandName="select" Text="view" HeaderText="Details" />
                                        <asp:BoundField DataField="DocNo" HeaderText="Doc No" />
                                        <asp:BoundField DataField="SaleId" HeaderText="SaleId" />
                                        <asp:BoundField DataField="CreatedAtUtc" HeaderText="Created (UTC)" />
                                        <asp:BoundField DataField="ShopLabel" HeaderText="Shop" />
                                        <asp:BoundField DataField="RegisterCode" HeaderText="Register" />
                                        <asp:BoundField DataField="CustomerLabel" HeaderText="Customer" />
                                        <asp:BoundField DataField="Total" HeaderText="Total" />
                                        <asp:BoundField DataField="Status" HeaderText="Status" />
                                    </Columns>
                                </asp:GridView>
                            </div>
                            <small class="grey-text">Rows are <b>Sale</b> where <code>Type='RETURN'</code>.</small>
                        </div>
                    </div>
                </div>
            </div>

            <!-- Drill-down -->
            <asp:Panel ID="PnlDetails" runat="server" Visible="false">
                <div class="row">
                    <!-- Return Lines -->
                    <div class="col s12 m7">
                        <div class="card">
                            <div class="card-content">
                                <span class="card-title"><i class="material-icons left">view_list</i>Return Lines</span>
                                <div class="responsive-table-wrapper">
                                    <asp:GridView ID="GVLines" runat="server" CssClass="striped responsive-table"
                                        AutoGenerateColumns="false" AllowPaging="true" PageSize="15"
                                        OnPageIndexChanging="GVLines_PageIndexChanging">
                                        <Columns>
                                            <asp:BoundField DataField="SaleLineId" HeaderText="LineId" />
                                            <asp:BoundField DataField="ProductName" HeaderText="Product" />
                                            <asp:BoundField DataField="VariantSku" HeaderText="Variant SKU" />
                                            <asp:BoundField DataField="Qty" HeaderText="Qty" />
                                            <asp:BoundField DataField="UnitPrice" HeaderText="Unit Price" />
                                            <asp:BoundField DataField="LineTotal" HeaderText="Line Total" />
                                        </Columns>
                                    </asp:GridView>
                                </div>
                            </div>
                        </div>
                    </div>

                    <!-- Stock Transactions -->
                    <div class="col s12 m5">
                        <div class="card">
                            <div class="card-content">
                                <span class="card-title"><i class="material-icons left">receipt_long</i>Related Stock Transactions</span>
                                <div class="responsive-table-wrapper">
                                    <asp:GridView ID="GVStockTxn" runat="server" CssClass="striped responsive-table"
                                        AutoGenerateColumns="false" AllowPaging="true" PageSize="10"
                                        OnPageIndexChanging="GVStockTxn_PageIndexChanging">
                                        <Columns>
                                            <asp:BoundField DataField="CreatedAtUtc" HeaderText="Created (UTC)" />
                                            <asp:BoundField DataField="TxnType" HeaderText="Type" />
                                            <asp:BoundField DataField="QtyDelta" HeaderText="Qty Δ" />
                                            <asp:BoundField DataField="UnitPrice" HeaderText="Unit Price" />
                                            <asp:BoundField DataField="RefTable" HeaderText="Ref Table" />
                                            <asp:BoundField DataField="RefId" HeaderText="Ref Id" />
                                            <asp:BoundField DataField="VariantSku" HeaderText="Variant SKU" />
                                            <asp:BoundField DataField="Notes" HeaderText="Notes" />
                                        </Columns>
                                    </asp:GridView>
                                </div>
                                <small class="grey-text">Filtered by <code>RefTable='Sale'</code> and this return’s <code>SaleId</code>, typically <code>TxnType='RETURN'</code>.</small>
                            </div>
                        </div>
                    </div>
                </div>

                <asp:HiddenField ID="HfSaleId" runat="server" />
                <asp:HiddenField ID="HfShopId" runat="server" />
            </asp:Panel>

        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
