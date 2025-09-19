<%@ Page Title="Returns" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true"
    CodeBehind="Returns.aspx.cs" Inherits="BoutiquePOS.Web.Returns" %>

<asp:Content ID="Head" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        /* Fix Materialize icon overlap */
        .input-field .prefix { top: 0.5rem; }
        .input-field input.validate + label,
        .input-field textarea + label,
        .input-field .select-wrapper + label { left: 3rem; }
        .card-title .right { float: right; }
        .grid-search { margin-top: 8px; }
        .validation-summary ul { margin-left: 18px; }
    </style>
</asp:Content>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />

    <asp:UpdatePanel ID="upMain" runat="server" UpdateMode="Conditional" ChildrenAsTriggers="true">
        <ContentTemplate>

            <!-- Quick help -->
            <div class="row">
                <div class="col s12 m7">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">help_outline</i>How to use</span>
                            <ol class="grey-text text-darken-1" style="padding-left:18px">
                                <li>Use <b>Recent Sales</b> (only <b>SALE</b> orders) to pick the original invoice. It shows Top 5 by default and Top 5 with filters.</li>
                                <li>Or type an <b>Original Doc No</b> and click <b>Load</b>.</li>
                                <li>Select a <b>Returnable Line</b>; the system auto-fills <b>Qty to Return</b> with the remaining quantity. Adjust if needed and click <b>Add</b>.</li>
                                <li>Review totals and click <b>Save Return</b>.</li>
                            </ol>
                            <small class="grey-text">All times UTC; returns save as negatives; FK/unique errors show friendly messages.</small>
                        </div>
                    </div>
                </div>
            </div>
              <!-- RECENT SALES (Type fixed to SALE) -->
  <div class="row">
      <div class="col s12">
          <div class="card">
              <div class="card-content">
                  <span class="card-title">
                      <i class="material-icons left">history</i>Recent Sales
                      <span class="right grey-text text-darken-1" style="font-size:0.9rem">
                          <asp:Label ID="lblRecentCaption" runat="server" Text="Top 5 (latest)"></asp:Label>
                      </span>
                  </span>

                  <!-- Filters row -->
                  <div class="row">
                      <div class="input-field col s12 m3">
                          <i class="material-icons prefix">confirmation_number</i>
                          <asp:TextBox ID="txtFilterDocNo" runat="server" CssClass="validate" MaxLength="40"></asp:TextBox>
                          <asp:Label AssociatedControlID="txtFilterDocNo" runat="server" Text="Doc No"></asp:Label>
                      </div>
                      <div class="input-field col s12 m3">
                          <i class="material-icons prefix">person_search</i>
                          <asp:TextBox ID="txtFilterCustomer" runat="server" CssClass="validate"></asp:TextBox>
                          <asp:Label AssociatedControlID="txtFilterCustomer" runat="server" Text="Customer (name/phone/email)"></asp:Label>
                      </div>
                      <div class="input-field col s12 m2">
                          <i class="material-icons prefix">filter_alt</i>
                          <asp:DropDownList ID="ddlFilterStatus" runat="server" CssClass="browser-default"></asp:DropDownList>
                          <label style="margin-left:44px;">Status</label>
                      </div>
                      <div class="input-field col s12 m2">
                          <i class="material-icons prefix">category</i>
                          <asp:DropDownList ID="ddlFilterType" runat="server" CssClass="browser-default" Enabled="false">
                              <asp:ListItem Text="SALE" Value="SALE" Selected="True"></asp:ListItem>
                          </asp:DropDownList>
                          <label style="margin-left:44px;">Type</label>
                      </div>
                      <div class="input-field col s12 m2">
                          <i class="material-icons prefix">schedule</i>
                          <asp:TextBox ID="txtDateFrom" runat="server" CssClass="validate" placeholder="YYYY-MM-DD"></asp:TextBox>
                          <asp:Label AssociatedControlID="txtDateFrom" runat="server" Text="Date From"></asp:Label>
                      </div>
                  </div>

                  <div class="row">
                      <div class="input-field col s12 m2">
                          <i class="material-icons prefix">schedule</i>
                          <asp:TextBox ID="txtDateTo" runat="server" CssClass="validate" placeholder="YYYY-MM-DD"></asp:TextBox>
                          <asp:Label AssociatedControlID="txtDateTo" runat="server" Text="Date To"></asp:Label>
                      </div>
                      <div class="input-field col s12 m2">
                          <i class="material-icons prefix">attach_money</i>
                          <asp:TextBox ID="txtMinAmount" runat="server" CssClass="validate" placeholder="Min"></asp:TextBox>
                          <asp:Label AssociatedControlID="txtMinAmount" runat="server" Text="Amount ≥"></asp:Label>
                      </div>
                      <div class="input-field col s12 m2">
                          <i class="material-icons prefix">attach_money</i>
                          <asp:TextBox ID="txtMaxAmount" runat="server" CssClass="validate" placeholder="Max"></asp:TextBox>
                          <asp:Label AssociatedControlID="txtMaxAmount" runat="server" Text="Amount ≤"></asp:Label>
                      </div>
                      <div class="col s12 m6 right-align" style="margin-top:16px">
                          <asp:Button ID="btnApplyFilters" runat="server" Text="Apply Filters" CssClass="btn waves-effect"
                              CausesValidation="false" OnClick="btnApplyFilters_Click" />
                          <asp:Button ID="btnResetFilters" runat="server" Text="Reset" CssClass="btn-flat"
                              CausesValidation="false" OnClick="btnResetFilters_Click" />
                      </div>
                  </div>

                  <asp:Label ID="lblRecentInfo" runat="server" CssClass="grey-text"></asp:Label>

                  <div class="responsive-table">
                      <asp:GridView ID="gvRecentSales" runat="server" CssClass="striped highlight"
                          AutoGenerateColumns="False" AllowPaging="False"
                          DataKeyNames="SaleId,DocNo"
                          OnRowCommand="gvRecentSales_RowCommand">
                          <Columns>
                              <asp:ButtonField CommandName="selectRow" Text="Select" ButtonType="Button"
                                  ControlStyle-CssClass="btn-flat" CausesValidation="false" />
                              <asp:BoundField DataField="SaleId" HeaderText="Id" />
                              <asp:BoundField DataField="DocNo" HeaderText="Doc No" />
                              <asp:BoundField DataField="Type" HeaderText="Type" />
                              <asp:BoundField DataField="Status" HeaderText="Status" />
                              <asp:BoundField DataField="CustomerName" HeaderText="Customer" />
                              <asp:BoundField DataField="Total" HeaderText="Total" />
                              <asp:BoundField DataField="CreatedAt" HeaderText="Created (UTC)" />
                          </Columns>
                      </asp:GridView>
                  </div>

              </div>
          </div>
      </div>
  </div>

            <!-- Validation summaries for scoped actions -->
            <asp:ValidationSummary ID="vsLoad" runat="server" CssClass="validation-summary card-panel red lighten-5"
                HeaderText="Please fix the following:" DisplayMode="BulletList" ValidationGroup="vgLoad" />
            <asp:ValidationSummary ID="vsAdd" runat="server" CssClass="validation-summary card-panel red lighten-5"
                HeaderText="Please fix the following:" DisplayMode="BulletList" ValidationGroup="vgAdd" />

            <!-- HEADER (Original doc) + TOTALS -->
            <div class="row">
                <div class="col s12 m5">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">assignment_return</i>Create Return</span>

                            <asp:HiddenField ID="hfOriginalSaleId" runat="server" />
                            <asp:HiddenField ID="hfReturnSaleId" runat="server" />

                            <div class="row">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">confirmation_number</i>
                                    <asp:TextBox ID="txtOriginalDocNo" runat="server" CssClass="validate" MaxLength="40"></asp:TextBox>
                                    <asp:Label AssociatedControlID="txtOriginalDocNo" runat="server" Text="Original Doc No *"></asp:Label>
                                    <asp:RequiredFieldValidator ID="rfvDoc" runat="server" ControlToValidate="txtOriginalDocNo"
                                        ErrorMessage="Original Doc No is required." CssClass="red-text text-darken-2"
                                        ValidationGroup="vgLoad" />
                                </div>
                            </div>

                            <div class="row">
                                <div class="col s12 right-align">
                                    <asp:Button ID="btnLoadSale" runat="server" Text="Load" CssClass="btn waves-effect"
                                        ValidationGroup="vgLoad" CausesValidation="true" OnClick="btnLoadSale_Click" />
                                    <asp:Button ID="btnNew" runat="server" Text="New" CssClass="btn-flat"
                                        CausesValidation="false" OnClick="btnNew_Click" />
                                </div>
                            </div>

                            <!-- Original sale summary -->
                            <div class="row">
                                <div class="col s12">
                                    <div class="grey lighten-4" style="padding:10px;border-radius:8px">
                                        <div><b>Original:</b> <asp:Label ID="lblOriginalSummary" runat="server" /></div>
                                        <div><b>Customer:</b> <asp:Label ID="lblCustomer" runat="server" /></div>
                                        <div><b>Created:</b> <asp:Label ID="lblCreatedAt" runat="server" /></div>
                                    </div>
                                </div>
                            </div>

                            <div class="row" style="margin-top:10px">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">notes</i>
                                    <asp:TextBox ID="txtNotes" runat="server" CssClass="materialize-textarea"></asp:TextBox>
                                    <asp:Label AssociatedControlID="txtNotes" runat="server" Text="Notes (optional)"></asp:Label>
                                </div>
                            </div>
                        </div>
                    </div>
                </div>

                <!-- Totals / Save -->
                <div class="col s12 m7">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">functions</i>Totals</span>
                            <div class="row">
                                <div class="col s6">
                                    <div>Subtotal:</div>
                                    <h6><asp:Label ID="lblSubtotal" runat="server" Text="0.00" /></h6>
                                </div>
                                <div class="col s6">
                                    <div>Tax:</div>
                                    <h6><asp:Label ID="lblTax" runat="server" Text="0.00" /></h6>
                                </div>
                            </div>
                            <div class="row">
                                <div class="col s6">
                                    <div>Discount:</div>
                                    <h6><asp:Label ID="lblDiscount" runat="server" Text="0.00" /></h6>
                                </div>
                                <div class="col s6">
                                    <div><b>Total (refund)</b>:</div>
                                    <h5><asp:Label ID="lblTotal" runat="server" Text="0.00" /></h5>
                                </div>
                            </div>

                            <div class="row right-align" style="margin-top:8px">
                                <asp:Button ID="btnSaveReturn" runat="server" Text="Save Return" CssClass="btn green waves-effect"
                                    CausesValidation="false" OnClick="btnSaveReturn_Click" />
                            </div>
                        </div>
                    </div>
                </div>
            </div>

          
            <!-- RETURNABLE + PENDING -->
            <div class="row">
                <div class="col s12 m6">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">list_alt</i>Returnable Lines</span>

                            <div class="row grid-search">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="txtSearch" runat="server" CssClass="validate" AutoPostBack="true"
                                        OnTextChanged="txtSearch_TextChanged"></asp:TextBox>
                                    <asp:Label AssociatedControlID="txtSearch" runat="server" Text="Filter by SKU/Barcode"></asp:Label>
                                </div>
                            </div>

                            <div class="responsive-table">
                                <asp:GridView ID="gvReturnable" runat="server" CssClass="striped highlight"
                                    AutoGenerateColumns="False" AllowPaging="True" PageSize="8"
                                    DataKeyNames="SaleLineId,ReturnableQty"
                                    OnPageIndexChanging="gvReturnable_PageIndexChanging"
                                    OnRowCommand="gvReturnable_RowCommand">
                                    <Columns>
                                        <asp:ButtonField CommandName="selectRow" Text="Select" ButtonType="Button"
                                            ControlStyle-CssClass="btn-flat" CausesValidation="false" />
                                        <asp:BoundField DataField="SaleLineId" HeaderText="LineId" />
                                        <asp:BoundField DataField="Display" HeaderText="Item" />
                                        <asp:BoundField DataField="SoldQty" HeaderText="Sold" />
                                        <asp:BoundField DataField="AlreadyReturnedQty" HeaderText="Returned" />
                                        <asp:BoundField DataField="ReturnableQty" HeaderText="Left" />
                                    </Columns>
                                </asp:GridView>
                            </div>

                            <div class="row" style="margin-top:8px">
                                <div class="input-field col s6">
                                    <i class="material-icons prefix">remove_shopping_cart</i>
                                    <asp:TextBox ID="txtReturnQty" runat="server" CssClass="validate"></asp:TextBox>
                                    <asp:Label AssociatedControlID="txtReturnQty" runat="server" Text="Qty to Return *"></asp:Label>
                                    <asp:RequiredFieldValidator ID="rfvQty" runat="server" ControlToValidate="txtReturnQty"
                                        ErrorMessage="Qty required." CssClass="red-text text-darken-2"
                                        ValidationGroup="vgAdd" />
                                </div>
                                <div class="col s6 right-align" style="margin-top:22px">
                                    <asp:Button ID="btnAdd" runat="server" Text="Add" CssClass="btn waves-effect"
                                        ValidationGroup="vgAdd" CausesValidation="true" OnClick="btnAdd_Click" />
                                </div>
                            </div>
                        </div>
                    </div>
                </div>

                <div class="col s12 m6">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">playlist_add_check</i>Return Items</span>
                            <div class="responsive-table">
                                <asp:GridView ID="gvPending" runat="server" CssClass="striped highlight"
                                    AutoGenerateColumns="False" DataKeyNames="TempId" OnRowCommand="gvPending_RowCommand">
                                    <Columns>
                                        <asp:ButtonField CommandName="removeRow" Text="Remove" ButtonType="Button"
                                            ControlStyle-CssClass="btn-flat red-text" CausesValidation="false" />
                                        <asp:BoundField DataField="Display" HeaderText="Item" />
                                        <asp:BoundField DataField="Qty" HeaderText="Qty" />
                                        <asp:BoundField DataField="UnitPrice" HeaderText="UnitPrice" />
                                        <asp:BoundField DataField="DiscountPct" HeaderText="Disc%" />
                                        <asp:BoundField DataField="TaxAmount" HeaderText="Tax" />
                                        <asp:BoundField DataField="LineTotal" HeaderText="Line Total" />
                                    </Columns>
                                </asp:GridView>
                            </div>
                        </div>
                    </div>
                </div>
            </div>

        </ContentTemplate>
        <Triggers>
            <asp:AsyncPostBackTrigger ControlID="btnLoadSale" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="btnNew" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="btnApplyFilters" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="btnResetFilters" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="gvRecentSales" EventName="RowCommand" />
            <asp:AsyncPostBackTrigger ControlID="txtSearch" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="gvReturnable" EventName="RowCommand" />
            <asp:AsyncPostBackTrigger ControlID="gvReturnable" EventName="PageIndexChanging" />
            <asp:AsyncPostBackTrigger ControlID="btnAdd" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="gvPending" EventName="RowCommand" />
            <asp:AsyncPostBackTrigger ControlID="btnSaveReturn" EventName="Click" />
        </Triggers>
    </asp:UpdatePanel>

    <script type="text/javascript">
        function Toast(msg) { M.toast({ html: msg }); }
        function initM() {
            M.updateTextFields();
            var selects = document.querySelectorAll('select');
            if (M.FormSelect) M.FormSelect.init(selects);
        }
        if (Sys && Sys.WebForms) {
            var prm = Sys.WebForms.PageRequestManager.getInstance();
            prm.add_endRequest(function () { initM(); });
        }
        document.addEventListener('DOMContentLoaded', function () { initM(); });
    </script>
</asp:Content>
