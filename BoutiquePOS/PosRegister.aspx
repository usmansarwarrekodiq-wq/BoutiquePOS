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
        /* Held bar pinned bottom */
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
    </style>
</asp:Content>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">

    <asp:MultiView ID="Mv" runat="server" ActiveViewIndex="0">

        <!-- =========================================
             VIEW 0 — ITEMS / CART ONLY
        ========================================== -->
        <asp:View ID="VwItems" runat="server">
            <div class="row">

                <!-- LEFT: Cart -->
                <div class="col s12 l8">
                    <div class="card section-card">
                        <div class="card-content">
<span class="card-title">
  <i class="material-icons left">point_of_sale</i> Register</span>
                            <a id="btnFull" href="#!" class="btn-flat right"><i class="material-icons">fullscreen</i></a>

 
    <i class="material-icons tiny left">store</i>
    <asp:Label ID="LblShopName" runat="server" Text="Shop: Main"></asp:Label>
</div>

                            <!-- Scan/Add -->
                            <div class="row slim">
                                <div class="input-field col s12 m7">
                                    <i class="material-icons prefix">qr_code_scanner</i>
                                    <asp:TextBox ID="TxtBarcode" runat="server" CssClass="validate" placeholder="Scan barcode or enter VariantId"></asp:TextBox>
                                    <span class="helper-text muted">Barcode (EAN/UPC) or VariantId</span>
                                </div>
                                <div class="input-field col s6 m2">
                                    <i class="material-icons prefix">format_list_numbered</i>
                                    <asp:TextBox ID="TxtQty" runat="server" Text="1" CssClass="validate"></asp:TextBox>
                                    <span class="helper-text muted">Qty</span>
                                </div>
                                <div class="input-field col s6 m3">
                                    <asp:Button ID="BtnAdd" runat="server" Text="Add Item" CssClass="btn teal" OnClick="BtnAdd_Click" />
                                    <asp:Button ID="BtnClear" runat="server" Text="New Sale" CssClass="btn-flat" OnClick="BtnClear_Click" />
                                </div>
                            </div>

                            <!-- Cart Grid (editable price/discount) -->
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
                        <asp:LinkButton runat="server" CssClass="chip held-chip" CommandName="resume" CommandArgument='<%# Eval("DocNo") %>' OnCommand="Held_Command">
                            <i class="material-icons">inventory_2</i>
                            <%# Eval("DocNo") %>
                        </asp:LinkButton>
                    </ItemTemplate>
                </asp:Repeater>
                <span class="muted"><asp:Label ID="LblHeldEmpty" runat="server" /></span>
            </div>
        </asp:View>

        <!-- =========================================
             VIEW 1 — PAYMENT / CHECKOUT (PKR, no partials)
        ========================================== -->
        <asp:View ID="VwPay" runat="server">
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

                <!-- Payments + Context (no partial) -->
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
                                <!-- Single-step checkout: apply + finalize, must cover full balance -->
                                <asp:Button ID="BtnFinalize" runat="server" Text="Complete Sale" CssClass="btn green" OnClick="BtnFinalize_Click" />
                            </div>

                            <div style="margin-top:10px;" class="muted">
                                <i class="material-icons tiny">info</i>
                                <asp:Label ID="P_Info" runat="server" />
                            </div>
                        </div>

                        <!-- Context at bottom -->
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

            <!-- Held bar also visible here -->
            <div class="held-bar">
                <i class="material-icons">history</i><strong>Held:</strong>
                <asp:Repeater ID="RptHeld2" runat="server">
                    <ItemTemplate>
                        <asp:LinkButton runat="server" CssClass="chip held-chip" CommandName="resume" CommandArgument='<%# Eval("DocNo") %>' OnCommand="Held_Command">
                            <i class="material-icons">inventory_2</i>
                            <%# Eval("DocNo") %>
                        </asp:LinkButton>
                    </ItemTemplate>
                </asp:Repeater>
                <span class="muted"><asp:Label ID="LblHeldEmpty2" runat="server" /></span>
            </div>
        </asp:View>

    </asp:MultiView>

    <script>

        document.addEventListener('DOMContentLoaded', function () {
            var btnFull = document.getElementById('btnFull');
            var shopbar = document.getElementById('register-shopbar');

            function addFsClass() {
                document.body.classList.add('register-fullscreen');
                if (shopbar) shopbar.style.display = ''; // keep mini shop bar
                if (btnFull) btnFull.style.display = 'none';
            }

            function removeFsClass() {
                document.body.classList.remove('register-fullscreen');
                if (shopbar) shopbar.style.display = '';
                if (btnFull) btnFull.style.display = 'inline-block';
            }

            function enterFull() {
                var el = document.documentElement;
                if (el.requestFullscreen) el.requestFullscreen();
                else if (el.webkitRequestFullscreen) el.webkitRequestFullscreen();
                else if (el.mozRequestFullScreen) el.mozRequestFullScreen();
                else if (el.msRequestFullscreen) el.msRequestFullscreen();

                addFsClass();
            }

            // Button only enters fullscreen
            if (btnFull) btnFull.addEventListener('click', function (e) {
                e.preventDefault();
                enterFull();
            });

            // Esc or user exit will trigger this
            function fsChangeHandler() {
                var fs = document.fullscreenElement || document.webkitFullscreenElement ||
                    document.mozFullScreenElement || document.msFullscreenElement;
                if (!fs) removeFsClass();
            }
            document.addEventListener('fullscreenchange', fsChangeHandler);
            document.addEventListener('webkitfullscreenchange', fsChangeHandler);
            document.addEventListener('mozfullscreenchange', fsChangeHandler);
            document.addEventListener('MSFullscreenChange', fsChangeHandler);
        });
    </script>

</asp:Content>
