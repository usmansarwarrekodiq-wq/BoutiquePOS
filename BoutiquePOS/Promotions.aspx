<%@ Page Title="Promotions" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="Promotions.aspx.cs" Inherits="BoutiquePOS.Promotions" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .form-row{margin-bottom:12px}
        .tight{margin-bottom:8px}
        .card-pad{padding:12px}
        .btn-row{display:flex;gap:8px;flex-wrap:wrap}
        .field-note{display:block;margin-top:-6px}
        .panel-note{padding:10px 12px}
        .grid-wrap{overflow:auto}
        .card-title i{margin-right:6px}
        .row-gap-6{margin-top:6px}
        .section-sub{font-weight:600;margin-top:8px;margin-bottom:6px;display:block}
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="SMP" runat="server" />
    <asp:UpdatePanel ID="UP1" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <!-- Quick guidance -->
            <div class="card-panel blue lighten-5 panel-note">
                <i class="material-icons left">info</i>
                <b>Tips:</b> Pick a <b>Shop</b> (optional), set <b>Name</b> &amp; <b>Type</b>, choose dates with the <b>calendar</b> or a <b>preset range</b>, and use <b>Payload Presets</b> to auto-build JSON.
            </div>

            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text text-darken-2" />

            <div class="row">

                <!-- LEFT: Editor -->
                <div class="col s12 l5">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">local_offer</i> Promotion</span>

                            <asp:HiddenField ID="HFId" runat="server" />

                            <!-- Shop selector (type-to-filter + dropdown) -->
                            <div class="card-panel card-pad">
                                <span class="section-sub">Shop</span>
                                <div class="input-field tight">
                                    <i class="material-icons prefix">store</i>
                                    <asp:TextBox ID="TxtShopFilter" runat="server" AutoPostBack="true" OnTextChanged="TxtShopFilter_TextChanged"></asp:TextBox>
                                    <label for="TxtShopFilter">Filter Shops</label>
                                    <span class="helper-text field-note">Type name/code to filter</span>
                                </div>
                                <div class="input-field tight">
                                    <asp:DropDownList ID="DdlShop" runat="server" CssClass="browser-default"></asp:DropDownList>
                                    <label class="active" for="DdlShop">Shop (optional)</label>
                                </div>
                            </div>

                            <!-- Name + Type -->
                            <span class="section-sub">Basics</span>
                            <div class="row tight">
                                <div class="col s12 m7">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtName" runat="server" MaxLength="120"></asp:TextBox>
                                        <label for="TxtName">Name *</label>
                                        <asp:RequiredFieldValidator ID="RFVName" runat="server" ControlToValidate="TxtName" ErrorMessage="Name required." Display="Dynamic" />
                                    </div>
                                </div>
                                <div class="col s12 m5">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtType" runat="server" MaxLength="30"></asp:TextBox>
                                        <label for="TxtType">Type *</label>
                                        <asp:RequiredFieldValidator ID="RFVType" runat="server" ControlToValidate="TxtType" ErrorMessage="Type required." Display="Dynamic" />
                                        <!-- HTML5 datalist with common suggestions -->
                                        <asp:Literal ID="LitTypeDatalist" runat="server" />
                                        <span class="helper-text field-note">e.g., PERCENT_OFF, AMOUNT_OFF, BUY_X_GET_Y</span>
                                    </div>
                                </div>
                            </div>

                            <!-- Dates + Stackable (Calendar + presets) -->
                            <span class="section-sub">Schedule</span>
                            <div class="row tight">
                                <div class="col s12">
                                    <div class="row">
                                        <div class="col s12 m6">
                                            <div class="input-field">
                                                <asp:TextBox ID="TxtStarts" runat="server" CssClass="datepicker" placeholder="yyyy-MM-dd"></asp:TextBox>
                                                <label for="TxtStarts">Starts On (UTC date)</label>
                                            </div>
                                        </div>
                                        <div class="col s12 m6">
                                            <div class="input-field">
                                                <asp:TextBox ID="TxtEnds" runat="server" CssClass="datepicker" placeholder="yyyy-MM-dd"></asp:TextBox>
                                                <label for="TxtEnds">Ends On (UTC date)</label>
                                            </div>
                                        </div>
                                    </div>
                                    <div class="row row-gap-6">
                                        <div class="col s12 m8">
                                            <div class="input-field tight">
                                                <asp:DropDownList ID="DdlDatePreset" runat="server" CssClass="browser-default" AutoPostBack="true" OnSelectedIndexChanged="DdlDatePreset_SelectedIndexChanged">
                                                    <asp:ListItem Text="-- date range presets --" Value="" />
                                                    <asp:ListItem Text="Today" Value="TODAY" />
                                                    <asp:ListItem Text="Next 7 days" Value="NEXT7" />
                                                    <asp:ListItem Text="This month" Value="MONTH" />
                                                    <asp:ListItem Text="Next 30 days" Value="NEXT30" />
                                                </asp:DropDownList>
                                                <label class="active" for="DdlDatePreset">Pick a preset</label>
                                            </div>
                                        </div>
                                        <div class="col s12 m4 right-align">
                                            <asp:Button ID="BtnApplyDatePreset" runat="server" Text="Apply Range" CssClass="btn-small" OnClick="BtnApplyDatePreset_Click" />
                                        </div>
                                    </div>
                                    <div class="row row-gap-6">
                                        <div class="col s12">
                                            <label><asp:CheckBox ID="ChkStack" runat="server" /><span>Stackable with other promos</span></label>
                                        </div>
                                    </div>
                                </div>
                            </div>

                            <!-- Coupon + MinSubtotal -->
                            <span class="section-sub">Rules</span>
                            <div class="row tight">
                                <div class="col s12 m6">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtCoupon" runat="server" MaxLength="40"></asp:TextBox>
                                        <label for="TxtCoupon">Coupon Code</label>
                                        <!-- Datalist populated from existing coupons -->
                                        <asp:Literal ID="LitCouponDatalist" runat="server" />
                                        <span class="helper-text">Start typing — suggestions from existing coupons.</span>
                                    </div>
                                </div>
                                <div class="col s12 m6">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtMinSubtotal" runat="server"></asp:TextBox>
                                        <label for="TxtMinSubtotal">Min Subtotal</label>
                                        <asp:RegularExpressionValidator ID="REVMin" runat="server" ControlToValidate="TxtMinSubtotal"
                                            ValidationExpression="^\d+(\.\d{1,4})?$" ErrorMessage="Up to 4 decimals." Display="Dynamic" />
                                    </div>
                                </div>
                            </div>

                            <!-- Payload Presets -->
                            <span class="section-sub">Payload Preset</span>
                            <div class="card-panel card-pad">
                                <div class="row tight">
                                    <div class="col s12 m8">
                                        <div class="input-field tight">
                                            <asp:DropDownList ID="DdlPayloadPreset" runat="server" CssClass="browser-default" AutoPostBack="true" OnSelectedIndexChanged="DdlPayloadPreset_SelectedIndexChanged">
                                                <asp:ListItem Text="-- pick payload preset --" Value="" />
                                                <asp:ListItem Text="Percent Off" Value="PERCENT_OFF" />
                                                <asp:ListItem Text="Amount Off" Value="AMOUNT_OFF" />
                                                <asp:ListItem Text="Buy X Get Y" Value="BUY_X_GET_Y" />
                                            </asp:DropDownList>
                                            <label class="active" for="DdlPayloadPreset">Preset</label>
                                        </div>
                                    </div>
                                    <div class="col s12 m4 right-align">
                                        <asp:Button ID="BtnApplyPayload" runat="server" Text="Apply Payload" CssClass="btn-small" OnClick="BtnApplyPayload_Click" />
                                    </div>
                                </div>

                                <!-- Percent Off fields -->
                                <div id="pnlPercent" runat="server" class="row tight" visible="false">
                                    <div class="col s12 m6">
                                        <div class="input-field">
                                            <asp:TextBox ID="TxtPct" runat="server" MaxLength="6"></asp:TextBox>
                                            <label for="TxtPct">% Off</label>
                                            <asp:RegularExpressionValidator ID="REVPct" runat="server" ControlToValidate="TxtPct" ValidationExpression="^\d+(\.\d{1,2})?$" ErrorMessage="e.g., 10 or 12.5" Display="Dynamic" />
                                        </div>
                                    </div>
                                    <div class="col s12 m6">
                                        <div class="input-field">
                                            <asp:TextBox ID="TxtMaxDisc" runat="server" MaxLength="12"></asp:TextBox>
                                            <label for="TxtMaxDisc">Max Discount (optional)</label>
                                            <asp:RegularExpressionValidator ID="REVMaxDisc" runat="server" ControlToValidate="TxtMaxDisc" ValidationExpression="^\d+(\.\d{1,4})?$" ErrorMessage="Up to 4 decimals" Display="Dynamic" />
                                        </div>
                                    </div>
                                </div>

                                <!-- Amount Off fields -->
                                <div id="pnlAmount" runat="server" class="row tight" visible="false">
                                    <div class="col s12 m6">
                                        <div class="input-field">
                                            <asp:TextBox ID="TxtAmt" runat="server" MaxLength="12"></asp:TextBox>
                                            <label for="TxtAmt">Amount Off</label>
                                            <asp:RegularExpressionValidator ID="REVAmt" runat="server" ControlToValidate="TxtAmt" ValidationExpression="^\d+(\.\d{1,4})?$" ErrorMessage="Up to 4 decimals" Display="Dynamic" />
                                        </div>
                                    </div>
                                </div>

                                <!-- Buy X Get Y fields (with product SKU autocomplete) -->
                                <div id="pnlBxGy" runat="server" class="row tight" visible="false">
                                    <div class="col s12 m6">
                                        <div class="input-field">
                                            <asp:TextBox ID="TxtBuySku" runat="server" MaxLength="60"></asp:TextBox>
                                            <label for="TxtBuySku">Buy SKU</label>
                                        </div>
                                    </div>
                                    <div class="col s12 m6">
                                        <div class="input-field">
                                            <asp:TextBox ID="TxtBuyQty" runat="server" MaxLength="8"></asp:TextBox>
                                            <label for="TxtBuyQty">Buy Qty</label>
                                            <asp:RegularExpressionValidator ID="REVBq" runat="server" ControlToValidate="TxtBuyQty" ValidationExpression="^\d+(\.\d{1,4})?$" ErrorMessage="Number" Display="Dynamic" />
                                        </div>
                                    </div>
                                    <div class="col s12 m6">
                                        <div class="input-field">
                                            <asp:TextBox ID="TxtGetSku" runat="server" MaxLength="60"></asp:TextBox>
                                            <label for="TxtGetSku">Get SKU</label>
                                        </div>
                                    </div>
                                    <div class="col s12 m6">
                                        <div class="input-field">
                                            <asp:TextBox ID="TxtGetQty" runat="server" MaxLength="8"></asp:TextBox>
                                            <label for="TxtGetQty">Get Qty</label>
                                            <asp:RegularExpressionValidator ID="REVGq" runat="server" ControlToValidate="TxtGetQty" ValidationExpression="^\d+(\.\d{1,4})?$" ErrorMessage="Number" Display="Dynamic" />
                                        </div>
                                    </div>
                                    <div class="col s12 m6">
                                        <div class="input-field">
                                            <asp:TextBox ID="TxtGetPct" runat="server" MaxLength="6"></asp:TextBox>
                                            <label for="TxtGetPct">Discount % on Get (optional)</label>
                                            <asp:RegularExpressionValidator ID="REVGpct" runat="server" ControlToValidate="TxtGetPct" ValidationExpression="^\d+(\.\d{1,2})?$" ErrorMessage="e.g., 100, 50" Display="Dynamic" />
                                        </div>
                                    </div>
                                    <!-- Shared datalist for SKUs -->
                                    <asp:Literal ID="LitSkuDatalist" runat="server" />
                                </div>
                            </div>

                            <!-- PayloadJson -->
                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtPayload" runat="server" TextMode="MultiLine" Rows="6"></asp:TextBox>
                                <label for="TxtPayload">Payload JSON</label>
                                <span class="helper-text">Auto-filled by preset; you may tweak.</span>
                            </div>

                            <!-- Active -->
                            <div class="row row-gap-6">
                                <div class="col s12">
                                    <label><asp:CheckBox ID="ChkActive" runat="server" Checked="true" /><span>Active</span></label>
                                </div>
                            </div>

                            <div class="card-action btn-row">
                                <asp:Button ID="BtnSave" runat="server" Text="Save" CssClass="btn" OnClick="BtnSave_Click" />
                                <asp:Button ID="BtnNew" runat="server" Text="New" CssClass="btn-flat" OnClick="BtnNew_Click" />
                                <asp:Button ID="BtnDelete" runat="server" Text="Delete" CssClass="btn red lighten-1" OnClick="BtnDelete_Click" />
                            </div>

                        </div>
                    </div>
                </div>

                <!-- RIGHT: Search + Grid -->
                <div class="col s12 l7">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">search</i> Find Promotions</span>

                            <div class="row tight">
                                <div class="input-field col s12 m8">
                                    <i class="material-icons prefix">filter_alt</i>
                                    <asp:TextBox ID="TxtSearch" runat="server"></asp:TextBox>
                                    <label for="TxtSearch">Search by name/coupon/shop</label>
                                </div>
                                <div class="col s12 m4">
                                    <asp:Button ID="BtnSearch" runat="server" Text="Search" CssClass="btn" OnClick="BtnSearch_Click" />
                                </div>
                            </div>

                            <div class="responsive-table grid-wrap">
                                <asp:GridView ID="GV" runat="server" CssClass="highlight striped" AutoGenerateColumns="False"
                                    DataKeyNames="PromotionId" AllowPaging="true" PageSize="12"
                                    OnPageIndexChanging="GV_PageIndexChanging" OnSelectedIndexChanged="GV_SelectedIndexChanged">
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                        <asp:BoundField DataField="PromotionId" HeaderText="ID" />
                                        <asp:BoundField DataField="ShopName" HeaderText="Shop" />
                                        <asp:BoundField DataField="Name" HeaderText="Name" />
                                        <asp:BoundField DataField="Type" HeaderText="Type" />
                                        <asp:BoundField DataField="CouponCode" HeaderText="Coupon" />
                                        <asp:CheckBoxField DataField="IsStackable" HeaderText="Stack" />
                                        <asp:CheckBoxField DataField="IsActive" HeaderText="Active" />
                                        <asp:BoundField DataField="StartsAtUtc" HeaderText="Starts (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" />
                                        <asp:BoundField DataField="EndsAtUtc" HeaderText="Ends (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" />
                                    </Columns>
                                </asp:GridView>
                            </div>

                        </div>
                    </div>
                </div>

            </div>

            <script type="text/javascript">
                function Toast(msg) { M.toast({ html: msg }); }
                function afterAjax() {
                    M.updateTextFields();
                    // init Materialize datepicker
                    var dps = document.querySelectorAll('.datepicker');
                    M.Datepicker.init(dps, { format: 'yyyy-mm-dd', autoClose: true });
                }
                document.addEventListener('DOMContentLoaded', afterAjax);
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(afterAjax);
            </script>

        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
