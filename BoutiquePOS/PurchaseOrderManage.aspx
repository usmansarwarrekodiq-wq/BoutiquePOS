<%@ Page Title="Manage Purchase Orders" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="PurchaseOrderManage.aspx.cs" Inherits="BoutiquePOS.Web.PurchaseOrderManage" %>

<asp:Content ID="Head" ContentPlaceHolderID="HeadContent" runat="server">
   
    <style>
        .mt8{margin-top:8px}
        .mt16{margin-top:16px}
        .input-field .prefix { top: .75rem; } /* prevent icon/label overlap */
        .grid-actions{white-space:nowrap}
        .danger { background:#ffebee; }
    </style>
    <script type="text/javascript">
        function Toast(msg){ M.toast({html: msg}); }
        function reinit(){
            if (M && M.updateTextFields) M.updateTextFields();
            var elems = document.querySelectorAll('select');
            if (M && M.FormSelect) M.FormSelect.init(elems);
        }
        document.addEventListener('DOMContentLoaded', reinit);
    </script>
</asp:Content>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
     <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />
    <asp:UpdatePanel ID="Upd" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <div class="card">
                <div class="card-content">
                    <span class="card-title"><i class="material-icons left">manage_search</i>Manage Purchase Orders</span>

                    <asp:ValidationSummary ID="ValSummary" runat="server" CssClass="red-text text-darken-2 mt8"
                        HeaderText="Please fix the following:" />

                    <div class="row">
                        <div class="input-field col s12 m4">
                            <i class="material-icons prefix">store</i>
                            <asp:DropDownList ID="DdShop" runat="server" CssClass="browser-default" AutoPostBack="true"
                                OnSelectedIndexChanged="DdShop_SelectedIndexChanged" />
                            <label class="active">Shop</label>
                            <asp:RequiredFieldValidator ID="ReqShop" runat="server" ControlToValidate="DdShop" InitialValue=""
                                ErrorMessage="Select a shop" CssClass="red-text" Display="Dynamic" />
                        </div>

                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">assignment</i>
                            <asp:DropDownList ID="DdPO" runat="server" CssClass="browser-default" AutoPostBack="true"
                                OnSelectedIndexChanged="DdPO_SelectedIndexChanged" />
                            <label class="active">Purchase Order (CREATED / DRAFT only)</label>
                        </div>

                        <div class="input-field col s12 m2">
                            <i class="material-icons prefix">info</i>
                            <asp:TextBox ID="TxtStatus" runat="server" ReadOnly="true" CssClass="validate" />
                            <label for="TxtStatus">Status</label>
                        </div>
                    </div>

                    <div class="row">
                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">local_shipping</i>
                            <asp:TextBox ID="TxtSupplier" runat="server" ReadOnly="true" CssClass="validate" />
                            <label for="TxtSupplier">Supplier</label>
                        </div>
                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">tag</i>
                            <asp:TextBox ID="TxtPONumber" runat="server" ReadOnly="true" CssClass="validate" />
                            <label for="TxtPONumber">PO Number</label>
                        </div>
                    </div>

                    <div class="mt8">
                        <asp:GridView ID="Grid" runat="server" CssClass="striped responsive-table"
                            AutoGenerateColumns="False" DataKeyNames="POLineId"
                            OnRowCommand="Grid_RowCommand">
                            <Columns>
                                <asp:TemplateField HeaderText="Actions">
                                    <ItemTemplate>
                                        <asp:Button ID="BtnDeleteLine" runat="server" Text="Delete"
                                            CommandName="DeleteLine" CommandArgument="<%# Container.DataItemIndex %>"
                                            CssClass="btn-small red lighten-1 waves-effect"
                                            OnClientClick="return confirm('Delete this PO line from database?');" />
                                    </ItemTemplate>
                                </asp:TemplateField>

                                <asp:BoundField DataField="POLineId" HeaderText="LineId" />
                                <asp:BoundField DataField="VariantId" HeaderText="VariantId" />
                                <asp:BoundField DataField="QtyOrdered" HeaderText="Ordered" DataFormatString="{0:N4}" />
                                <asp:BoundField DataField="QtyReceived" HeaderText="Received" DataFormatString="{0:N4}" />
                                <asp:BoundField DataField="CostPrice" HeaderText="Cost" DataFormatString="{0:N4}" />
                                <asp:BoundField DataField="TaxRateId" HeaderText="TaxRateId" />
                            </Columns>
                        </asp:GridView>
                    </div>

                    <div class="mt16">
                        <asp:Button ID="BtnDeletePO" runat="server" CssClass="btn red darken-2 waves-effect"
                            Text="Delete Entire PO"
                            OnClientClick="return confirm('Delete this entire PO (header + all lines) from database?');"
                            OnClick="BtnDeletePO_Click" />
                    </div>

                    <div class="mt8 danger">
                        <small class="red-text text-darken-2">
                            Deleting is only allowed for POs with Status = DRAFT or CREATED, and where all lines have QtyReceived = 0.
                        </small>
                    </div>
                </div>
            </div>

        </ContentTemplate>
        <Triggers>
            <asp:AsyncPostBackTrigger ControlID="DdShop" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="DdPO" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="BtnDeletePO" EventName="Click" />
        </Triggers>
    </asp:UpdatePanel>
</asp:Content>
