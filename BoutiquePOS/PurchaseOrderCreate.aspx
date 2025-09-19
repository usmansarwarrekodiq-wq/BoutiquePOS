<%@ Page Title="Create Purchase Order" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="PurchaseOrderCreate.aspx.cs" Inherits="BoutiquePOS.Web.PurchaseOrderCreate" %>

<asp:Content ID="Head" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        .toolbar { display:flex; gap:12px; align-items:center; flex-wrap:wrap; }
        .mt8{margin-top:8px}
        .mt16{margin-top:16px}
        .grid-actions{white-space:nowrap}
        .input-field .prefix { top: .75rem; } /* prevent icon/label overlap */
        .autocomplete-content { max-height: 280px; overflow:auto; }
    </style>
    <script type="text/javascript">
        function Toast(msg) { M.toast({ html: msg }); }

        // Variant Autocomplete (Materialize)
        var _varAuto = null;
        function initVariantAuto() {
            var el = document.getElementById('<%= TxtVariantSearch.ClientID %>');
            if (!el || !M || !M.Autocomplete) return;
            _varAuto = M.Autocomplete.init(el, {
                data: {}, minLength: 1,
                onAutocomplete: function (txt) {
                    // When user selects, we already set hidden via keyup fetch; keep text as-is
                }
            });

            // fetch on input
            el.addEventListener('keyup', function () {
                var q = el.value || '';
                if (q.length < 1) return;
                if (typeof (PageMethods) === 'undefined') return;
                // include Shop context so we can prefer variants stocked in that shop if desired
                var shopId = document.getElementById('<%= DdShop.ClientID %>').value || '';
                PageMethods.VariantSuggest(q, shopId, function(res){
                    var data = {};
                    // res: [{VariantId, Label, Barcode}]
                    for (var i=0;i<res.length;i++){
                        var r = res[i];
                        // Visible text for the user:
                        var caption = r.Label + (r.Barcode ? (' ['+r.Barcode+']') : '') + ' (#' + r.VariantId + ')';
                        data[caption] = null;
                    }
                    var inst = M.Autocomplete.getInstance(el);
                    inst.updateData(data);
                    inst.open();

                    // When the user picks an entry, try to parse VariantId at the end "(#123)"
                    // Also keep the hidden field up-to-date on each fetch for exact match cases
                    setTimeout(function(){
                        var list = el.parentNode.querySelector('.autocomplete-content');
                        if(!list) return;
                        list.addEventListener('click', function(ev){
                            var t = ev.target && ev.target.textContent ? ev.target.textContent : '';
                            var id = (t.match(/\(#(\d+)\)\s*$/) || [])[1];
                            if(id){
                                document.getElementById('<%= HfVariantId.ClientID %>').value = id;
                            }
                        }, { once: true });
                    }, 0);
                }, function(err){});
            });

            // Manual blur parse fallback
            el.addEventListener('blur', function(){
                var t = el.value || '';
                var id = (t.match(/\(#(\d+)\)\s*$/) || [])[1];
                document.getElementById('<%= HfVariantId.ClientID %>').value = id ? id : '';
            });
        }

        function reinitMaterialize() {
            if (M && M.updateTextFields) M.updateTextFields();
            var elemsSel = document.querySelectorAll('select');
            if (M && M.FormSelect) M.FormSelect.init(elemsSel);
            initVariantAuto();
        }

        document.addEventListener('DOMContentLoaded', reinitMaterialize);
    </script>
</asp:Content>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
        <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />
    <asp:UpdatePanel ID="Upd" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <div class="card">
                <div class="card-content">
                    <span class="card-title"><i class="material-icons left">assignment</i>Create Purchase Order</span>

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

                        <div class="input-field col s12 m4">
                            <i class="material-icons prefix">local_shipping</i>
                            <asp:DropDownList ID="DdSupplier" runat="server" CssClass="browser-default"></asp:DropDownList>
                            <label class="active">Supplier</label>
                            <asp:RequiredFieldValidator ID="ReqSupplier" runat="server" ControlToValidate="DdSupplier" InitialValue=""
                                ErrorMessage="Select a supplier" CssClass="red-text" Display="Dynamic" />
                        </div>

                        <div class="input-field col s12 m4">
                            <i class="material-icons prefix">tag</i>
                            <asp:TextBox ID="TxtPONumber" runat="server" CssClass="validate" />
                            <label for="TxtPONumber">PO Number (leave blank to auto)</label>
                        </div>
                    </div>

                    <!-- Line entry -->
                    <div class="row">
                        <div class="input-field col s12 m5">
                            <i class="material-icons prefix">qr_code</i>
                            <asp:TextBox ID="TxtVariantSearch" runat="server" CssClass="autocomplete" />
                            <asp:HiddenField ID="HfVariantId" runat="server" />
                            <label for="TxtVariantSearch">Variant (type SKU / Barcode / Name, then pick)</label>
                        </div>

                        <div class="input-field col s12 m2">
                            <i class="material-icons prefix">production_quantity_limits</i>
                            <asp:TextBox ID="TxtQty" runat="server" CssClass="validate" />
                            <label for="TxtQty">QtyOrdered</label>
                        </div>

                        <div class="input-field col s12 m2">
                            <i class="material-icons prefix">payments</i>
                            <asp:TextBox ID="TxtCost" runat="server" CssClass="validate" />
                            <label for="TxtCost">CostPrice</label>
                        </div>

                        <div class="input-field col s12 m3">
                            <i class="material-icons prefix">percent</i>
                            <asp:DropDownList ID="DdTax" runat="server" CssClass="browser-default"></asp:DropDownList>
                            <label class="active">Tax Rate (optional)</label>
                        </div>
                    </div>

                    <div class="toolbar mt8">
                        <asp:Button ID="BtnAddLine" runat="server" CssClass="btn waves-effect" Text="Add Line" OnClick="BtnAddLine_Click" />
                        <asp:Button ID="BtnClearLine" runat="server" CssClass="btn-flat waves-effect" Text="Clear Line" OnClick="BtnClearLine_Click" />
                    </div>

                    <div class="mt16">
                        <asp:GridView ID="Grid" runat="server" CssClass="striped responsive-table"
                            AutoGenerateColumns="False" DataKeyNames="RowNo"
                            OnRowCommand="Grid_RowCommand">
                            <Columns>
                                <asp:ButtonField Text="Remove" CommandName="Remove" />
                                <asp:BoundField DataField="RowNo" HeaderText="#" />
                                <asp:BoundField DataField="VariantId" HeaderText="VariantId" />
                                <asp:BoundField DataField="QtyOrdered" HeaderText="Qty" DataFormatString="{0:N4}" />
                                <asp:BoundField DataField="CostPrice" HeaderText="Cost" DataFormatString="{0:N4}" />
                                <asp:BoundField DataField="TaxRateId" HeaderText="TaxRateId" />
                            </Columns>
                        </asp:GridView>
                    </div>

                    <div class="mt16">
                        <asp:Label ID="LblPing" runat="server" />
                        <asp:Button ID="BtnSave" runat="server" CssClass="btn waves-effect" Text="Save PO" OnClick="BtnSave_Click" />
                    </div>
                </div>
            </div>
              <div class="table-wrap mt-16">
<asp:GridView ID="gvPO" runat="server" AutoGenerateColumns="False"
    OnRowDataBound="gvPO_RowDataBound">
    <Columns>
         
        <asp:BoundField DataField="POId" HeaderText="PO ID" />
        <asp:BoundField DataField="PONumber" HeaderText="PO Number" />
        <asp:BoundField DataField="SupplierId" HeaderText="Supplier" />
        <asp:BoundField DataField="Status" HeaderText="Status" />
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
            <asp:AsyncPostBackTrigger ControlID="BtnAddLine" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="BtnClearLine" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="BtnSave" EventName="Click" />
        </Triggers>


    </asp:UpdatePanel>
</asp:Content>
