<%@ Page Title="Stock Transfers" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="StockTransfers.aspx.cs" Inherits="BoutiquePOS.StockTransfers" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .form-row { margin-bottom: 12px; }
        .tight      { margin-bottom: 8px; }
        .card-pad   { padding: 12px; }
        .card-title i { margin-right: 6px; }
        .btn-row { display:flex; gap:8px; flex-wrap:wrap; }
        .field-note { margin-top:-8px; display:block; }
        .panel-note { padding:10px 12px; }
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="SMP" runat="server" />
    <asp:UpdatePanel ID="UP1" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <!-- Top notes: simple how-to -->
            <div class="card-panel blue lighten-5 panel-note">
                <i class="material-icons left">info</i>
                <b>How this works:</b>
                <ul class="tight" style="margin-left:18px;">
                    <li>Choose <b>From Shop</b> and <b>To Shop</b>. Use the filter boxes to quickly find a shop.</li>
                    <li>Keep status <b>DRAFT</b> while adding lines. Click <b>Save</b> first, then add product lines below.</li>
                    <li>Use the product filter to find a variant; set <b>Qty</b>, then <b>Add/Update Line</b>.</li>
                    <li>When delivered, click <b>Mark Received</b> to set <b>RECEIVED</b> and timestamp.</li>
                </ul>
            </div>

            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text text-darken-2" />

            <div class="row">

                <!-- LEFT COLUMN: header + lines -->
                <div class="col s12 l5">

                    <!-- Transfer header -->
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">sync_alt</i> Stock Transfer</span>
                            <asp:HiddenField ID="HFId" runat="server" />

                            <!-- From/To on one row for better alignment -->
                            <div class="row tight">
                                <div class="col s12 m6">
                                    <div class="card-panel card-pad">
                                        <div class="input-field tight">
                                            <i class="material-icons prefix tooltipped" data-position="bottom" data-tooltip="Type to narrow shops">search</i>
                                            <asp:TextBox ID="TxtFromShopFilter" runat="server" AutoPostBack="true" OnTextChanged="TxtFromShopFilter_TextChanged"></asp:TextBox>
                                            <label for="TxtFromShopFilter">Filter From Shop</label>
                                            <span class="helper-text field-note">Start typing a shop name or code</span>
                                        </div>
                                        <div class="input-field tight">
                                            <asp:DropDownList ID="DdlFromShop" runat="server" CssClass="browser-default"></asp:DropDownList>
                                            <label class="active" for="DdlFromShop">From Shop *</label>
                                            <asp:RequiredFieldValidator ID="RFVFrom" runat="server" ControlToValidate="DdlFromShop" InitialValue="" ErrorMessage="From Shop required." Display="Dynamic" />
                                        </div>
                                    </div>
                                </div>

                                <div class="col s12 m6">
                                    <div class="card-panel card-pad">
                                        <div class="input-field tight">
                                            <i class="material-icons prefix tooltipped" data-position="bottom" data-tooltip="Type to narrow shops">search</i>
                                            <asp:TextBox ID="TxtToShopFilter" runat="server" AutoPostBack="true" OnTextChanged="TxtToShopFilter_TextChanged"></asp:TextBox>
                                            <label for="TxtToShopFilter">Filter To Shop</label>
                                            <span class="helper-text field-note">Start typing a shop name or code</span>
                                        </div>
                                        <div class="input-field tight">
                                            <asp:DropDownList ID="DdlToShop" runat="server" CssClass="browser-default"></asp:DropDownList>
                                            <label class="active" for="DdlToShop">To Shop *</label>
                                            <asp:RequiredFieldValidator ID="RFVTo" runat="server" ControlToValidate="DdlToShop" InitialValue="" ErrorMessage="To Shop required." Display="Dynamic" />
                                        </div>
                                    </div>
                                </div>
                            </div>

                            <!-- Status row -->
                            <div class="row tight">
                                <div class="col s12 m6">
                                    <div class="input-field">
                                        <asp:DropDownList ID="DdlStatus" runat="server" CssClass="browser-default">
                                            <asp:ListItem Text="DRAFT" Value="DRAFT" />
                                            <asp:ListItem Text="SENT" Value="SENT" />
                                            <asp:ListItem Text="RECEIVED" Value="RECEIVED" />
                                        </asp:DropDownList>
                                        <label class="active" for="DdlStatus">Status *</label>
                                        <span class="helper-text field-note">Keep in DRAFT until all lines are added</span>
                                    </div>
                                </div>
                                <div class="col s12 m6">
                                    <div class="grey-text" style="margin-top:18px;">
                                        <i class="material-icons tiny">access_time</i>
                                        <asp:Label ID="LblCreated" runat="server" /> ·
                                        <asp:Label ID="LblReceived" runat="server" />
                                    </div>
                                </div>
                            </div>

                            <!-- Actions -->
                            <div class="card-action btn-row">
                                <asp:Button ID="BtnSave" runat="server" Text="Save" CssClass="btn" OnClick="BtnSave_Click" />
                                <asp:Button ID="BtnNew" runat="server" Text="New" CssClass="btn-flat" OnClick="BtnNew_Click" />
                                <asp:Button ID="BtnDelete" runat="server" Text="Delete" CssClass="btn red lighten-1" OnClick="BtnDelete_Click" />
                                <asp:Button ID="BtnMarkReceived" runat="server" Text="Mark Received" CssClass="btn green" OnClick="BtnMarkReceived_Click" />
                            </div>
                        </div>
                    </div>

                    <!-- Lines block -->
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">playlist_add</i> Lines</span>
                            <asp:HiddenField ID="HFLineId" runat="server" />

                            <div class="row tight">
                                <div class="col s12 m8">
                                    <div class="input-field tight">
                                        <i class="material-icons prefix tooltipped" data-position="bottom" data-tooltip="Search by product name, SKU or barcode">search</i>
                                        <asp:TextBox ID="TxtVariantFilter" runat="server" AutoPostBack="true" OnTextChanged="TxtVariantFilter_TextChanged"></asp:TextBox>
                                        <label for="TxtVariantFilter">Find product/variant</label>
                                        <span class="helper-text field-note">Type at least 2 letters</span>
                                    </div>
                                    <div class="input-field tight">
                                        <asp:DropDownList ID="DdlVariant" runat="server" CssClass="browser-default"></asp:DropDownList>
                                        <label class="active" for="DdlVariant">Variant *</label>
                                        <asp:RequiredFieldValidator ID="RFVVar" runat="server" ControlToValidate="DdlVariant" InitialValue="" ErrorMessage="Variant required." Display="Dynamic" />
                                    </div>
                                </div>
                                <div class="col s12 m4">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtQty" runat="server"></asp:TextBox>
                                        <label for="TxtQty">Qty *</label>
                                        <asp:RequiredFieldValidator ID="RFVQty" runat="server" ControlToValidate="TxtQty" ErrorMessage="Qty required." Display="Dynamic" />
                                        <asp:RegularExpressionValidator ID="REVQty" runat="server" ControlToValidate="TxtQty" ValidationExpression="^\d+(\.\d{1,4})?$" ErrorMessage="Invalid quantity." Display="Dynamic" />
                                        <span class="helper-text field-note">Use positive numbers; decimals allowed</span>
                                    </div>
                                </div>
                            </div>

                            <div class="card-action btn-row">
                                <asp:Button ID="BtnAddLine" runat="server" Text="Add/Update Line" CssClass="btn" OnClick="BtnAddLine_Click" />
                                <asp:Button ID="BtnNewLine" runat="server" Text="Clear" CssClass="btn-flat" OnClick="BtnNewLine_Click" />
                                <asp:Button ID="BtnDeleteLine" runat="server" Text="Delete Line" CssClass="btn red lighten-1" OnClick="BtnDeleteLine_Click" />
                            </div>
                        </div>
                    </div>
                </div>

                <!-- RIGHT COLUMN: search + grids -->
                <div class="col s12 l7">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">search</i> Find Transfers</span>
                            <div class="row tight">
                                <div class="input-field col s12 m8">
                                    <i class="material-icons prefix">filter_alt</i>
                                    <asp:TextBox ID="TxtSearch" runat="server"></asp:TextBox>
                                    <label for="TxtSearch">Search by status or shop</label>
                                    <span class="helper-text field-note">Example: DRAFT, or shop name</span>
                                </div>
                                <div class="input-field col s12 m4">
                                    <asp:DropDownList ID="DdlStatusFilter" runat="server" CssClass="browser-default">
                                        <asp:ListItem Text="-- any status --" Value="" />
                                        <asp:ListItem Text="DRAFT" Value="DRAFT" />
                                        <asp:ListItem Text="SENT" Value="SENT" />
                                        <asp:ListItem Text="RECEIVED" Value="RECEIVED" />
                                    </asp:DropDownList>
                                    <label class="active" for="DdlStatusFilter">Status filter</label>
                                </div>
                                <div class="col s12">
                                    <asp:Button ID="BtnSearch" runat="server" Text="Search" CssClass="btn" OnClick="BtnSearch_Click" />
                                </div>
                            </div>

                            <div class="responsive-table">
                                <asp:GridView ID="GV" runat="server" CssClass="highlight striped" AutoGenerateColumns="False"
                                    DataKeyNames="TransferId" AllowPaging="true" PageSize="10"
                                    OnPageIndexChanging="GV_PageIndexChanging" OnSelectedIndexChanged="GV_SelectedIndexChanged">
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                        <asp:BoundField DataField="TransferId" HeaderText="ID" />
                                        <asp:BoundField DataField="FromShop" HeaderText="From" />
                                        <asp:BoundField DataField="ToShop" HeaderText="To" />
                                        <asp:BoundField DataField="Status" HeaderText="Status" />
                                        <asp:BoundField DataField="CreatedAtUtc" HeaderText="Created (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" />
                                        <asp:BoundField DataField="ReceivedAtUtc" HeaderText="Received (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" />
                                    </Columns>
                                </asp:GridView>
                            </div>
                        </div>
                    </div>

                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">list_alt</i> Lines for selected transfer</span>
                            <div class="responsive-table">
                                <asp:GridView ID="GVLines" runat="server" CssClass="highlight striped" AutoGenerateColumns="False"
                                    DataKeyNames="TransferLineId" AllowPaging="true" PageSize="10"
                                    OnPageIndexChanging="GVLines_PageIndexChanging" OnSelectedIndexChanged="GVLines_SelectedIndexChanged">
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                        <asp:BoundField DataField="TransferLineId" HeaderText="LineId" />
                                        <asp:BoundField DataField="VariantLabel" HeaderText="Variant" />
                                        <asp:BoundField DataField="Qty" HeaderText="Qty" />
                                    </Columns>
                                </asp:GridView>
                            </div>
                        </div>
                    </div>
                </div>

            </div>

            <script type="text/javascript">
                function Toast(msg) { M.toast({ html: msg }); }

                // Re-init Materialize after partial postbacks
                function afterAjax() {
                    var tElems = document.querySelectorAll('.tooltipped');
                    try { M.Tooltip.init(tElems); } catch (e) { }
                    M.updateTextFields();
                }
                document.addEventListener('DOMContentLoaded', afterAjax);
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(afterAjax);
            </script>

        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
