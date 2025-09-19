<%@ Page Title="Receive Purchase Order" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="PurchaseOrderReceive.aspx.cs" Inherits="BoutiquePOS.Web.PurchaseOrderReceive" %>

<asp:Content ID="Head" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        .mt8{margin-top:8px}
        .input-field .prefix { top: .75rem; }
        .toolbar { display:flex; gap:12px; align-items:center; flex-wrap:wrap; }
        <style>
  .row-draft    { background: #eceff1; }  /* blue-grey lighten-5 */
  .row-created  { background: #e3f2fd; }  /* blue lighten-5 */
  .row-partial  { background: #fff8e1; }  /* amber lighten-5 */
  .row-received { background: #e8f5e9; }  /* green lighten-5 */
  .row-canceled { background: #ffebee; }  /* red lighten-5 */
</style>

    
    <script type="text/javascript">
        function Toast(msg){ M.toast({html: msg}); }
        function reinit(){
            if (M && M.updateTextFields) M.updateTextFields();
            var elems = document.querySelectorAll('select');
            if (window.M && M.FormSelect) M.FormSelect.init(elems);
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
                    <span class="card-title"><i class="material-icons left">assignment_turned_in</i>Receive Purchase Order</span>

                    <asp:ValidationSummary ID="ValSummary" runat="server" CssClass="red-text text-darken-2 mt8"
                        HeaderText="Please fix the following:" />

                    <div class="row">
                        <div class="input-field col s12 m4">
                            <i class="material-icons prefix">store</i>
                            <asp:DropDownList ID="DdShop" runat="server" CssClass="browser-default" AutoPostBack="true" OnSelectedIndexChanged="DdShop_SelectedIndexChanged"></asp:DropDownList>
                            <label class="active">Shop</label>
                            <asp:RequiredFieldValidator ID="ReqShop" runat="server" ControlToValidate="DdShop" InitialValue=""
                                ErrorMessage="Select a shop" CssClass="red-text" Display="Dynamic" />
                        </div>

                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">inventory</i>
                            <asp:DropDownList ID="DdPO" runat="server" CssClass="browser-default" AutoPostBack="true" OnSelectedIndexChanged="DdPO_SelectedIndexChanged"></asp:DropDownList>
                            <label class="active">Purchase Order</label>
                            <asp:RequiredFieldValidator ID="ReqPO" runat="server" ControlToValidate="DdPO" InitialValue=""
                                ErrorMessage="Select a PO" CssClass="red-text" Display="Dynamic" />
                        </div>
                    </div>

                    <div class="mt8">
                        <asp:GridView ID="Grid" runat="server" CssClass="striped responsive-table" AutoGenerateColumns="False" DataKeyNames="POLineId">
                            <Columns>
                                <asp:BoundField DataField="POLineId" HeaderText="LineId" />
                                <asp:BoundField DataField="VariantId" HeaderText="VariantId" />
                                <asp:BoundField DataField="QtyOrdered" HeaderText="Ordered" DataFormatString="{0:N4}" />
                                <asp:BoundField DataField="QtyReceived" HeaderText="Already Received" DataFormatString="{0:N4}" />
                                <asp:TemplateField HeaderText="Receive Now">
                                    <ItemTemplate>
                                        <asp:TextBox ID="TxtReceiveNow" runat="server" Text='<%# Bind("ReceiveNow") %>' CssClass="validate" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="CostPrice" HeaderText="Cost" DataFormatString="{0:N4}" />
                            </Columns>
                        </asp:GridView>
                    </div>

                    <div class="mt8">
                        <asp:Button ID="BtnReceive" runat="server" CssClass="btn waves-effect" Text="Save Receive" OnClick="BtnReceive_Click" />
                    </div>

                </div>
            </div>

                          <div class="table-wrap mt-16">
<asp:GridView ID="gvPO" runat="server" AutoGenerateColumns="False"
    OnRowDataBound="gvPO_RowDataBound">
    <Columns>
         <asp:TemplateField HeaderText="Status">
    <ItemTemplate>
        <span runat="server" id="SpStatus" class="chip"><%# Eval("Status") %></span>
    </ItemTemplate>
</asp:TemplateField>
        <asp:BoundField DataField="POId" HeaderText="PO ID" />
        <asp:BoundField DataField="PONumber" HeaderText="PO Number" />
        <asp:BoundField DataField="SupplierId" HeaderText="Supplier" />
       
        <asp:BoundField DataField="OrderedAtUtc" HeaderText="Ordered (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" />
        <asp:BoundField DataField="ReceivedAtUtc" HeaderText="Received (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" />
        <asp:TemplateField HeaderText="Lines">
            <ItemTemplate>
                <asp:GridView ID="gvDetails" runat="server" AutoGenerateColumns="False">
                    <Columns>
                        <asp:BoundField DataField="POLineId" HeaderText="Line ID" />
                        <asp:BoundField DataField="VariantId" HeaderText="Variant" />
                        <asp:BoundField DataField="QtyOrdered" HeaderText="Qty Ordered" />
                        <asp:BoundField DataField="QtyReceived" HeaderText="Qty Received" />
                        <asp:BoundField DataField="CostPrice" HeaderText="Cost Price" DataFormatString="{0:N2}" />
                        <asp:BoundField DataField="TaxRateId" HeaderText="Tax Rate" />
                    </Columns>
                </asp:GridView>
            </ItemTemplate>
        </asp:TemplateField>
    </Columns>
</asp:GridView>
                              </div>
        </ContentTemplate>
        <Triggers>
            <asp:AsyncPostBackTrigger ControlID="DdShop" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="DdPO" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="BtnReceive" EventName="Click" />
        </Triggers>
    </asp:UpdatePanel>
</asp:Content>
