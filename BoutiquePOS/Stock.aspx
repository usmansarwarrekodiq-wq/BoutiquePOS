<%@ Page Title="Stock" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="Stock.aspx.cs" Inherits="BoutiquePOS.Web.StockPage" %>

<asp:Content ID="Head" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        .toolbar { display:flex; gap:12px; align-items:center; flex-wrap:wrap; }
        .toolbar .input-field { margin:0; }
        .card .card-content { padding: 14px; }
        .grid-actions { white-space:nowrap; }
        .mt8 { margin-top:8px; }
    </style>
    <script type="text/javascript">
        function Toast(msg) { M.toast({ html: msg }); }
        function pageInit(){
            if (typeof (M) !== 'undefined' && M.updateTextFields) { M.updateTextFields(); }
        }
        document.addEventListener('DOMContentLoaded', pageInit);
    </script>
</asp:Content>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
 
    <asp:UpdatePanel ID="UpdMain" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <div class="row">
                <div class="col s12">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">inventory_2</i>Stock</span>

                            <asp:ValidationSummary ID="ValSummary" runat="server" CssClass="red-text text-darken-2 mt8"
                                HeaderText="Please fix the following:" />

                            <div class="toolbar">
                                <div class="input-field">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="TxtSearch" runat="server" CssClass="validate" placeholder="Search by SKU / Barcode / Variant SKU"></asp:TextBox>
                                </div>
                                <asp:Button ID="BtnSearch" runat="server" CssClass="btn waves-effect" Text="Search" OnClick="BtnSearch_Click" />
                                <asp:Button ID="BtnClear" runat="server" CssClass="btn-flat waves-effect" Text="Clear" OnClick="BtnClear_Click" />
                            </div>

                            <div class="row">
                                <div class="input-field col s12 m3">
                                    <i class="material-icons prefix">store</i>
                                    <asp:TextBox ID="TxtShopId" runat="server" CssClass="validate" />
                                    <label for="TxtShopId">ShopId</label>
                                    <asp:RequiredFieldValidator ID="ReqShop" runat="server" ControlToValidate="TxtShopId" ErrorMessage="ShopId required" Display="Dynamic" CssClass="red-text" />
                                </div>

                                <div class="input-field col s12 m4">
                                    <i class="material-icons prefix">qr_code</i>
                                    <asp:TextBox ID="TxtVariantId" runat="server" CssClass="validate" />
                                    <label for="TxtVariantId">VariantId</label>
                                    <asp:RequiredFieldValidator ID="ReqVariant" runat="server" ControlToValidate="TxtVariantId" ErrorMessage="VariantId required" Display="Dynamic" CssClass="red-text" />
                                </div>

                                <div class="input-field col s12 m3">
                                    <i class="material-icons prefix">production_quantity_limits</i>
                                    <asp:TextBox ID="TxtOnHand" runat="server" CssClass="validate" />
                                    <label for="TxtOnHand">OnHand</label>
                                    <asp:RequiredFieldValidator ID="ReqOnHand" runat="server" ControlToValidate="TxtOnHand" ErrorMessage="OnHand required" Display="Dynamic" CssClass="red-text" />
                                </div>

                                <div class="input-field col s12 m2">
                                    <i class="material-icons prefix">lock</i>
                                    <asp:TextBox ID="TxtReserved" runat="server" CssClass="validate" />
                                    <label for="TxtReserved">Reserved</label>
                                    <asp:RequiredFieldValidator ID="ReqReserved" runat="server" ControlToValidate="TxtReserved" ErrorMessage="Reserved required" Display="Dynamic" CssClass="red-text" />
                                </div>
                            </div>

                            <div class="mt8">
                                <asp:Button ID="BtnNew" runat="server" CssClass="btn waves-effect" Text="New" OnClick="BtnNew_Click" />
                                <asp:Button ID="BtnSave" runat="server" CssClass="btn waves-effect" Text="Save" OnClick="BtnSave_Click" />
                                <asp:Button ID="BtnDelete" runat="server" CssClass="btn red lighten-1 waves-effect" Text="Delete" OnClick="BtnDelete_Click" OnClientClick="return confirm('Delete this row?');" />
                            </div>

                            <div class="mt8">
                                <asp:GridView ID="Grid" runat="server" CssClass="striped responsive-table"
                                    AutoGenerateColumns="False" AllowPaging="true" PageSize="12"
                                    OnPageIndexChanging="Grid_PageIndexChanging"
                                    OnSelectedIndexChanged="Grid_SelectedIndexChanged">
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="True" HeaderText="Edit" />
                                        <asp:BoundField DataField="ShopId" HeaderText="ShopId" />
                                        <asp:BoundField DataField="VariantId" HeaderText="VariantId" />
                                        <asp:BoundField DataField="VariantSku" HeaderText="Variant SKU" />
                                        <asp:BoundField DataField="Barcode" HeaderText="Barcode" />
                                        <asp:BoundField DataField="OnHand" HeaderText="OnHand" DataFormatString="{0:N4}" />
                                        <asp:BoundField DataField="Reserved" HeaderText="Reserved" DataFormatString="{0:N4}" />
                                    </Columns>
                                </asp:GridView>
                            </div>

                        </div>
                    </div>
                </div>
            </div>

        </ContentTemplate>
        <Triggers>
            <asp:AsyncPostBackTrigger ControlID="BtnSearch" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="BtnClear" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="BtnSave" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="BtnDelete" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="BtnNew" EventName="Click" />
        </Triggers>
    </asp:UpdatePanel>
</asp:Content>
