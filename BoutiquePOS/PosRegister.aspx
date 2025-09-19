<%@ Page Title="POS Register" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="PosRegister.aspx.cs" Inherits="BoutiquePOS.Web.PosRegister" %>
<asp:Content ID="Head" ContentPlaceHolderID="HeadContent" runat="server">
    <link href="https://fonts.googleapis.com/icon?family=Material+Icons" rel="stylesheet" />
    <style>
        .cart-table td, .cart-table th { padding: 10px 8px; vertical-align: middle; }
        .cart-table .small { width:92px; text-align:center; }
        .totals .collection-item { display:flex; justify-content:space-between; }
        .section-card { border-radius:14px; box-shadow:0 10px 24px rgba(0,0,0,.06); }
        .muted { color:#78909c; }
        .action-row { display:flex; gap:8px; justify-content:flex-end; flex-wrap: wrap; }
        .row.slim { margin-bottom:8px; }
        .held-bar {
            position: sticky; bottom: 0; z-index: 3;
            background:#ffffff; border-top:1px solid rgba(0,0,0,.08);
            padding:8px 12px; display:flex; align-items:center; gap:8px; flex-wrap:wrap;
            box-shadow: 0 -6px 18px rgba(0,0,0,.06);
            border-radius: 12px 12px 0 0;
        }
        .held-chip { display:inline-flex; align-items:center; gap:6px; }
        .held-chip .material-icons { font-size: 16px; }
        .currency { font-variant-numeric: tabular-nums; }
        /* Fullscreen chrome hiding (if not already in Site.css) */
        body.register-fullscreen .app-bar{display:none!important}
        body.register-fullscreen .sidenav,body.register-fullscreen .sidenav.sidenav-fixed{display:none!important}
        @media(min-width:993px){body.register-fullscreen main.page-wrap{margin-left:0!important}}
        body.register-fullscreen footer.page-footer{display:none!important}
    </style>
</asp:Content>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">

    <!-- PROXY (because ScriptManager is in Master) -->
    <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />

    <!-- Parent UpdatePanel so MultiView swaps render on AJAX -->
    <asp:UpdatePanel ID="UpMain" runat="server" UpdateMode="Conditional" ChildrenAsTriggers="false">
        <ContentTemplate>

            <asp:MultiView ID="Mv" runat="server" ActiveViewIndex="0">

                <!-- ========================= VIEW 0 — ITEMS / CART ========================= -->
                <asp:View ID="VwItems" runat="server">
                    <asp:UpdatePanel ID="UpCart" runat="server" UpdateMode="Conditional">
                        <ContentTemplate>

                            <div class="row">

                                <!-- LEFT: Register -->
                                <div class="col s12 l8">
                                    <div class="card section-card">
                                        <div class="card-content">
                                            <span class="card-title">
                                                <i class="material-icons left">point_of_sale</i> Register
                                                <!-- Fullscreen (enter only; exit via Esc) -->
                                                <a id="btnFull" href="#!" class="btn-flat right" title="Fullscreen">
                                                    <i class="material-icons">fullscreen</i>
                                                </a>
                                            </span>

                                            <!-- Mini shop bar -->
                                            <div id="register-shopbar" class="grey lighten-4" style="padding:6px 12px; margin-bottom:8px; border-radius:8px;">
                                                <i class="material-icons tiny left">store</i>
                                                <asp:Label ID="LblShopName" runat="server" Text="Shop: Main"></asp:Label>
                                            </div>

                                            <!-- Smart search -->
                                            <div class="row slim">
                                                <div class="input-field col s12 m8">
                                                    <i class="material-icons prefix">search</i>
                                                    <input type="text" id="TxtSearch" class="autocomplete" placeholder="Search: barcode / code / id / name" autocomplete="off" />
                                                    <asp:HiddenField ID="HfVariantId" runat="server" />
                                                    <span class="helper-text muted">Type to search… press Enter to add first match (or pick from list)</span>
                                                </div>
                                                <div class="input-field col s6 m2">
                                                    <i class="material-icons prefix">format_list_numbered</i>
                                                    <asp:TextBox ID="TxtQty" runat="server" Text="1" CssClass="validate"></asp:TextBox>
                                                    <span class="helper-text muted">Qty</span>
                                                </div>
                                                <div class="input-field col s6 m2">
                                                    <asp:Button ID="BtnAdd" runat="server" Text="Add Item" CssClass="btn teal" OnClick="BtnAdd_Click" />
                                                </div>
                                            </div>

                                            <!-- Cart Grid -->
                                            <div class="responsive-table">
                                                <asp:GridView ID="GridCart" runat="server" AutoGenerateColumns="False" CssClass="striped cart-table"
                                                    OnRowCommand="GridCart_RowCommand" DataKeyNames="SaleLineId">
                                                    <Columns>
                                                        <asp:BoundField DataField="SaleLineId" HeaderText="#" />
                                                        <asp:BoundField DataField="VariantId" HeaderText="Variant" />
                                                        <asp:BoundField DataField="Qty" HeaderText="Qty" DataFormatString="{0:n2}" />
                                                        <asp:TemplateField HeaderText="Unit Price (₨)">
                                                            <ItemTemplate>
                                                                <asp:TextBox ID="TxtUnitPrice" runat="server" CssClass="small"
                                                                    Text='<%# Eval("UnitPrice","{0:n2}") %>' />
                                                            </ItemTemplate>
                                                        </asp:TemplateField>
                                                        <asp:TemplateField HeaderText="Disc %">
                                                            <ItemTemplate>
                                                                <asp:TextBox ID="TxtDiscPct" runat="server" CssClass="small"
                                                                    Text='<%# Eval("DiscountPct","{0:n2}") %>' />
                                                            </ItemTemplate>
                                                        </asp:TemplateField>
                                                        <asp:TemplateField HeaderText="Disc Amt (₨)">
                                                            <ItemTemplate>
                                                                <asp:TextBox ID="TxtDiscAmt" runat="server" CssClass="small"
                                                                    Text='<%# Eval("DiscountAmount","{0:n2}") %>' />
                                                            </ItemTemplate>
                                                        </asp:TemplateField>
                                                        <asp:BoundField DataField="TaxAmount" HeaderText="Tax (₨)" DataFormatString="{0:n2}" />
                                                        <asp:BoundField DataField="LineTotal" HeaderText="Total (₨)" DataFormatString="{0:n2}" />
                                                        <asp:ButtonField CommandName="upd" Text="Update" ControlStyle-CssClass="btn blue lighten-1" />
                                                        <asp:ButtonField CommandName="del" Text="Remove" ControlStyle-CssClass="btn-flat red-text" />
                                                    </Columns>
                                                </asp:GridView>
                                            </div>

                                            <!-- Coupon + Hold/Resume -->
                                            <div class="row slim">
                                                <div class="input-field col s8 m6">
                                                    <i class="material-icons prefix">confirmation_number</i>
                                                    <asp:TextBox ID="TxtCoupon" runat="server" placeholder="Coupon code"></asp:TextBox>
                                                </div>
                                                <div class="input-field col s4 m3">
                                                    <asp:Button ID="BtnApplyCoupon" runat="server" Text="Apply Coupon" CssClass="btn blue" OnClick="BtnApplyCoupon_Click" />
                                                </div>
                                                <div class="input-field col s12 m3 right-align">
                                                    <asp:Button ID="BtnHold" runat="server" Text="Hold Sale" CssClass="btn grey darken-1" OnClick="BtnHold_Click" />
                                                </div>
                                                <div class="input-field col s7 m6">
                                                    <i class="material-icons prefix">history</i>
                                                    <asp:TextBox ID="TxtResumeDoc" runat="server" placeholder="DocNo to resume (e.g., S000123)"></asp:TextBox>
                                                </div>
                                                <div class="input-field col s5 m3">
                                                    <asp:Button ID="BtnResume" runat="server" Text="Resume" CssClass="btn orange" OnClick="BtnResume_Click" />
                                                </div>
                                            </div>

                                            <div class="action-row" style="margin-top:8px;">
                                                <asp:Button ID="BtnProceed" runat="server" Text="Proceed to Checkout" CssClass="btn green" OnClick="BtnProceed_Click" />
                                                <asp:Button ID="BtnClear" runat="server" Text="New Sale" CssClass="btn-flat" OnClick="BtnClear_Click" />
                                            </div>

                                            <div style="margin-top:10px;" class="muted">
                                                <i class="material-icons tiny">info</i>
                                                <asp:Label ID="LblInfo" runat="server" />
                                            </div>

                                        </div>
                                    </div>
                                </div>

                                <!-- RIGHT: Totals -->
                                <div class="col s12 l4">
                                    <div class="card section-card">
                                        <div class="card-content">
                                            <span class="card-title"><i class="material-icons left">receipt_long</i> Totals</span>
                                            <ul class="collection totals">
                                                <li class="collection-item"><span>Subtotal</span><span class="currency">₨ <asp:Label ID="LblSubtotal" runat="server" Text="0.00" /></span></li>
                                                <li class="collection-item"><span>Discount</span><span class="currency">₨ <asp:Label ID="LblDiscount" runat="server" Text="0.00" /></span></li>
                                                <li class="collection-item"><span>Tax</span><span class="currency">₨ <asp:Label ID="LblTax" runat="server" Text="0.00" /></span></li>
                                                <li class="collection-item"><strong>Total</strong><strong class="currency">₨ <asp:Label ID="LblTotal" runat="server" Text="0.00" /></strong></li>
                                            </ul>
                                        </div>
                                    </div>
                                </div>

                            </div>

                            <!-- Held bar (bottom) -->
                            <div class="held-bar">
                                <i class="material-icons">history</i><strong>Held:</strong>
                                <asp:Repeater ID="RptHeld" runat="server">
                                    <ItemTemplate>
                                        <span class="chip held-chip">
                                            <asp:LinkButton runat="server" CommandName="resume" CommandArgument='<%# Eval("DocNo") %>' OnCommand="Held_Command" ToolTip="Resume">
                                                <i class="material-icons">inventory_2</i> <%# Eval("DocNo") %>
                                            </asp:LinkButton>
                                            <asp:LinkButton runat="server" CssClass="red-text text-darken-2" CommandName="cancel" CommandArgument='<%# Eval("DocNo") %>' OnCommand="Held_Command" ToolTip="Cancel">
                                                <i class="material-icons" style="font-size:16px">close</i>
                                            </asp:LinkButton>
                                        </span>
                                    </ItemTemplate>
                                </asp:Repeater>
                                <span class="muted"><asp:Label ID="LblHeldEmpty" runat="server" /></span>
                            </div>

                        </ContentTemplate>
                        <Triggers>
                            <asp:AsyncPostBackTrigger ControlID="BtnAdd" EventName="Click" />
                            <asp:AsyncPostBackTrigger ControlID="BtnClear" EventName="Click" />
                            <asp:AsyncPostBackTrigger ControlID="BtnApplyCoupon" EventName="Click" />
                            <asp:AsyncPostBackTrigger ControlID="GridCart" EventName="RowCommand" />
                            <asp:AsyncPostBackTrigger ControlID="BtnHold" EventName="Click" />
                            <asp:AsyncPostBackTrigger ControlID="BtnResume" EventName="Click" />
                        </Triggers>
                    </asp:UpdatePanel>
                </asp:View>
             
                <!-- ========================= VIEW 1 — PAYMENT / CHECKOUT ========================= -->
                <asp:View ID="VwPay" runat="server">
                    <asp:UpdatePanel ID="UpPay" runat="server" UpdateMode="Conditional">
                        <ContentTemplate>

                            <div class="row">

                                <!-- Order Summary -->
                                <div class="col s12 l6">
                                    <div class="card section-card">
                                        <div class="card-content">
                                            <span class="card-title"><i class="material-icons left">assignment</i> Order Summary (PKR)</span>
                                            <div class="responsive-table">
                                                <asp:GridView ID="GridSummary" runat="server" AutoGenerateColumns="False" CssClass="striped cart-table">
                                                    <Columns>
                                                        <asp:BoundField DataField="VariantId" HeaderText="Variant" />
                                                        <asp:BoundField DataField="Qty" HeaderText="Qty" DataFormatString="{0:n2}" />
                                                        <asp:BoundField DataField="LineTotal" HeaderText="Total (₨)" DataFormatString="{0:n2}" />
                                                    </Columns>
                                                </asp:GridView>
                                            </div>
                                            <ul class="collection totals" style="margin-top:12px;">
                                                <li class="collection-item"><span>Subtotal</span><span class="currency">₨ <asp:Label ID="P_Subtotal" runat="server" Text="0.00" /></span></li>
                                                <li class="collection-item"><span>Discount</span><span class="currency">₨ <asp:Label ID="P_Discount" runat="server" Text="0.00" /></span></li>
                                                <li class="collection-item"><span>Tax</span><span class="currency">₨ <asp:Label ID="P_Tax" runat="server" Text="0.00" /></span></li>
                                                <li class="collection-item"><strong>Total</strong><strong class="currency">₨ <asp:Label ID="P_Total" runat="server" Text="0.00" /></strong></li>
                                                <li class="collection-item"><span>Paid</span><span class="currency">₨ <asp:Label ID="P_Paid" runat="server" Text="0.00" /></span></li>
                                                <li class="collection-item"><strong>Balance</strong><strong class="currency">₨ <asp:Label ID="P_Balance" runat="server" Text="0.00" /></strong></li>
                                            </ul>
                                            <asp:Button ID="BtnBackToItems" runat="server" Text="Back to Items" CssClass="btn-flat" OnClick="BtnBackToItems_Click" />
                                        </div>
                                    </div>
                                </div>

                                <!-- Pay + Context -->
                                <div class="col s12 l6">
                                    <div class="card section-card">
                                        <div class="card-content">
                                            <span class="card-title"><i class="material-icons left">payments</i> Pay (PKR)</span>

                                            <div class="row slim">
                                                <div class="input-field col s7">
                                                    <i class="material-icons prefix">card_giftcard</i>
                                                    <asp:TextBox ID="TxtGiftCode" runat="server" placeholder="Gift card code (optional)"></asp:TextBox>
                                                </div>
                                                <div class="input-field col s5">
                                                    <asp:TextBox ID="TxtGiftAmount" runat="server" placeholder="Gift amount"></asp:TextBox>
                                                </div>
                                            </div>

                                            <div class="row slim">
                                                <div class="input-field col s7">
                                                    <i class="material-icons prefix">payments</i>
                                                    <asp:TextBox ID="TxtCashReceived" runat="server" placeholder="Cash received (₨)"></asp:TextBox>
                                                </div>
                                                <div class="input-field col s5">
                                                    <label class="active">Change Due (₨)</label>
                                                    <div class="chip" style="margin-top:18px;"><asp:Label ID="LblChangeDue" runat="server" Text="0.00" /></div>
                                                </div>
                                            </div>

                                            <div class="action-row">
                                                <asp:Button ID="BtnFinalize" runat="server" Text="Complete Sale" CssClass="btn green" OnClick="BtnFinalize_Click" />
                                            </div>

                                            <div style="margin-top:10px;" class="muted">
                                                <i class="material-icons tiny">info</i>
                                                <asp:Label ID="P_Info" runat="server" />
                                            </div>
                                        </div>

                                        <!-- Context -->
                                        <div class="card-content">
                                            <span class="card-title"><i class="material-icons left">store</i> Context</span>
                                            <div class="row slim">
                                                <div class="input-field col s6">
                                                    <asp:TextBox ID="TxtShopId" runat="server" Text="1"></asp:TextBox>
                                                    <label for="TxtShopId" class="active">ShopId</label>
                                                </div>
                                                <div class="input-field col s6">
                                                    <asp:TextBox ID="TxtRegisterId" runat="server" Text="1"></asp:TextBox>
                                                    <label for="TxtRegisterId" class="active">RegisterId</label>
                                                </div>
                                                <div class="input-field col s6">
                                                    <asp:TextBox ID="TxtUserId" runat="server" Text="1"></asp:TextBox>
                                                    <label for="TxtUserId" class="active">Cashier UserId</label>
                                                </div>
                                                <div class="input-field col s6">
                                                    <asp:TextBox ID="TxtCustomerId" runat="server"></asp:TextBox>
                                                    <label for="TxtCustomerId" class="active">CustomerId (optional)</label>
                                                </div>
                                            </div>
                                        </div>

                                    </div>
                                </div>

                            </div>

                            <!-- Held bar (bottom) -->
                            <div class="held-bar">
                                <i class="material-icons">history</i><strong>Held:</strong>
                                <asp:Repeater ID="RptHeld2" runat="server">
                                    <ItemTemplate>
                                        <span class="chip held-chip">
                                            <asp:LinkButton runat="server" CommandName="resume" CommandArgument='<%# Eval("DocNo") %>' OnCommand="Held_Command" ToolTip="Resume">
                                                <i class="material-icons">inventory_2</i> <%# Eval("DocNo") %>
                                            </asp:LinkButton>
                                            <asp:LinkButton runat="server" CssClass="red-text text-darken-2" CommandName="cancel" CommandArgument='<%# Eval("DocNo") %>' OnCommand="Held_Command" ToolTip="Cancel">
                                                <i class="material-icons" style="font-size:16px">close</i>
                                            </asp:LinkButton>
                                        </span>
                                    </ItemTemplate>
                                </asp:Repeater>
                                <span class="muted"><asp:Label ID="LblHeldEmpty2" runat="server" /></span>
                            </div>

                        </ContentTemplate>
                        <Triggers>
                            <asp:AsyncPostBackTrigger ControlID="BtnBackToItems" EventName="Click" />
                            <asp:AsyncPostBackTrigger ControlID="BtnFinalize" EventName="Click" />
                        </Triggers>
                    </asp:UpdatePanel>
                </asp:View>

            </asp:MultiView>
                            <!-- Points Lookup -->
<div class="card">
  <div class="card-content">
    <span class="card-title"><i class="material-icons left">stars</i> Loyalty Points</span>
    <div class="row">
      <div class="input-field col s12 m6">
        <i class="material-icons prefix">person</i>
        <asp:DropDownList ID="ddlCustPts" runat="server" CssClass="browser-default" />
        <label class="active" for="ddlCustPts">Customer</label>
      </div>
      <div class="input-field col s12 m4">
        <i class="material-icons prefix">store</i>
        <asp:DropDownList ID="ddlShopPts" runat="server" CssClass="browser-default" />
        <label class="active" for="ddlShopPts">Shop (optional)</label>
      </div>
      <div class="input-field col s12 m2" style="margin-top:18px;">
        <asp:Button ID="btnCheckPts" runat="server" CssClass="btn waves-effect" Text="Check"
            OnClick="btnCheckPts_Click" />
      </div>
    </div>
    <div class="row">
      <div class="col s12">
        <asp:Label ID="lblPtsResult" runat="server" CssClass="flow-text"></asp:Label>
      </div>
    </div>
  </div>
</div>

        </ContentTemplate>
        <Triggers>
            <asp:AsyncPostBackTrigger ControlID="BtnProceed" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="BtnBackToItems" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="BtnFinalize" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="BtnHold" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="BtnResume" EventName="Click" />
        </Triggers>
    </asp:UpdatePanel>

    <!-- Cash Payment Modal -->
    <div id="modal-cash" class="modal">
      <div class="modal-content">
        <h5><i class="material-icons left">payments</i> Cash Payment (PKR)</h5>
        <p class="grey-text" id="cash-balance-hint">Balance: ₨ 0.00</p>
        <div class="input-field">
          <i class="material-icons prefix">payments</i>
          <input id="cash-modal-amount" type="number" step="0.01" inputmode="decimal" placeholder="Enter cash received" />
          <label for="cash-modal-amount" class="active">Cash received (₨)</label>
        </div>
        <div class="chip">Change: ₨ <span id="cash-modal-change">0.00</span></div>
      </div>
      <div class="modal-footer">
        <a href="#!" class="modal-close btn-flat">Cancel</a>
        <a href="#!" id="cash-modal-apply" class="btn green">Apply & Complete</a>
      </div>
    </div>

    <!-- JS: fullscreen, keys, cash modal, autocomplete (rebounds after AJAX) -->
    <script>
    document.addEventListener('DOMContentLoaded', function () {

      function bindRegisterEvents() {
        // ===== Fullscreen (enter only; exit via Esc)
        var btnFull = document.getElementById('btnFull');
        var shopbar = document.getElementById('register-shopbar');
        function addFsClass(){ document.body.classList.add('register-fullscreen'); if (shopbar) shopbar.style.display=''; if (btnFull) btnFull.style.display='none'; }
        function removeFsClass(){ document.body.classList.remove('register-fullscreen'); if (shopbar) shopbar.style.display=''; if (btnFull) btnFull.style.display='inline-block'; }
        function enterFull(){
          var el=document.documentElement;
          if(el.requestFullscreen) el.requestFullscreen();
          else if(el.webkitRequestFullscreen) el.webkitRequestFullscreen();
          else if(el.mozRequestFullScreen) el.mozRequestFullScreen();
          else if(el.msRequestFullscreen) el.msRequestFullscreen();
          addFsClass();
        }
        if (btnFull) { btnFull.onclick = function(e){ e.preventDefault(); enterFull(); }; }
        function fsChangeHandler(){ var fs=document.fullscreenElement||document.webkitFullscreenElement||document.mozFullScreenElement||document.msFullscreenElement; if(!fs) removeFsClass(); }
        document.removeEventListener('fullscreenchange', fsChangeHandler);
        document.addEventListener('fullscreenchange', fsChangeHandler);

        // ===== Prevent Enter from full postback (except cash modal)
        var form = document.getElementById('form1');
        if (form) {
          form.onkeydown = function (e) {
            if (e.key === 'Enter') {
              var inCashModal = !!(e.target && e.target.closest('#modal-cash'));
              if (!inCashModal) e.preventDefault();
            }
          };
        }

        // ===== Cash modal
        var modalEl = document.getElementById('modal-cash');
        var modal = M.Modal.getInstance(modalEl) || M.Modal.init(modalEl, { dismissible: true });
        function n2(x){ return (Number(x)||0).toFixed(2); }
        function tryOpenCashModal() {
          var balEl = document.getElementById('<%= P_Balance.ClientID %>');
          var visible = balEl && balEl.offsetParent !== null;
          if (visible) {
            var balance = parseFloat((balEl.innerText || "0").replace(/,/g,''));
            document.getElementById('cash-balance-hint').textContent = 'Balance: ₨ ' + n2(balance);
            document.getElementById('cash-modal-amount').value = '';
            document.getElementById('cash-modal-change').textContent = '0.00';
            modal.open();
            setTimeout(function(){ document.getElementById('cash-modal-amount').focus(); }, 50);
          }
        }
        tryOpenCashModal();

        var amt = document.getElementById('cash-modal-amount');
        if (amt) {
          amt.oninput = function(){
            var bal = parseFloat((document.getElementById('<%= P_Balance.ClientID %>')?.innerText || "0").replace(/,/g,''));
            var cash = parseFloat(amt.value || '0');
            document.getElementById('cash-modal-change').textContent = n2(Math.max(0, cash - bal));
          };
        }
        var btnApply = document.getElementById('cash-modal-apply');
        if (btnApply) {
          btnApply.onclick = function(){
            var bal = parseFloat((document.getElementById('<%= P_Balance.ClientID %>')?.innerText || "0").replace(/,/g,''));
            var cash = parseFloat((document.getElementById('cash-modal-amount').value || '0'));
            if (cash < bal) { M.toast({html:'Cash is less than balance. Partial payments are disabled.', displayLength:2500}); return; }
            var mainCash = document.getElementById('<%= TxtCashReceived.ClientID %>');
            if (mainCash) mainCash.value = n2(cash);
            modal.close();
            document.getElementById('<%= BtnFinalize.ClientID %>').click();
          };
        }

        // ===== Autocomplete search (barcode / code / id / name)
        const tb = document.getElementById('TxtSearch');
        const qtyEl = document.getElementById('<%= TxtQty.ClientID %>');
        const hfVariant = document.getElementById('<%= HfVariantId.ClientID %>');
          const btnAdd = document.getElementById('<%= BtnAdd.ClientID %>');
            let acInstance = null;
            function initAutocomplete(items) {
                const data = {};
                (items || []).forEach(x => { data[x.label] = null; });
                if (acInstance) acInstance.destroy();
                acInstance = M.Autocomplete.init(tb, {
                    data: data,
                    minLength: 1,
                    onAutocomplete: function (selected) {
                        const hit = (window.__lastAutoItems || []).find(x => x.label === selected);
                        if (hit) {
                            hfVariant.value = hit.variantId;
                            if (btnAdd) btnAdd.click();
                            tb.value = '';
                            hfVariant.value = '';
                            if (qtyEl) qtyEl.value = '1';
                        }
                    }
                });
            }
            let t = null;
            if (tb) {
                tb.addEventListener('input', function () {
                    const q = tb.value.trim();
                    if (!q) { initAutocomplete([]); return; }
                    clearTimeout(t);
                    t = setTimeout(function () {
                        PageMethods.SearchProducts(q, function (res) {
                            const items = (res || []).map(r => ({ label: r.Label, variantId: r.VariantId }));
                            window.__lastAutoItems = items;
                            initAutocomplete(items);
                            if (items.length > 0) {
                                const inst = M.Autocomplete.getInstance(tb);
                                if (inst) inst.open();
                            }
                        }, function (err) { console.warn('SearchProducts failed', err); initAutocomplete([]); });
                    }, 150);
                });
                tb.addEventListener('keydown', function (e) {
                    if (e.key === 'Enter') {
                        e.preventDefault();
                        const items = window.__lastAutoItems || [];
                        if (items.length > 0) {
                            hfVariant.value = items[0].variantId;
                            if (btnAdd) btnAdd.click();
                            tb.value = ''; hfVariant.value = ''; if (qtyEl) qtyEl.value = '1';
                        } else {
                            hfVariant.value = '';
                            if (btnAdd) btnAdd.click();
                            tb.value = '';
                        }
                    }
                });
            }
        }

        // initial bind + rebind after AJAX
        bindRegisterEvents();
        var prm = Sys.WebForms.PageRequestManager.getInstance();
        prm.add_endRequest(function () { bindRegisterEvents(); });
    });
    </script>
</asp:Content>
