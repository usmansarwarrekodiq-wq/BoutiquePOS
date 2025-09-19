<%@ Page Title="Supplier Returns" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="SupplierReturns.aspx.cs" Inherits="BoutiquePOS.SupplierReturns" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .form-row{margin-bottom:12px}
        .tight{margin-bottom:8px}
        .card-pad{padding:12px}
        .btn-row{display:flex;gap:8px;flex-wrap:wrap}
        .field-note{margin-top:-8px;display:block}
        .panel-note{padding:10px 12px}
        .card-title i{margin-right:6px}
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="SMP" runat="server" />
    <asp:UpdatePanel ID="UP1" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <!-- Quick guidance -->
            <div class="card-panel blue lighten-5 panel-note">
                <i class="material-icons left">info</i>
                <b>How this works:</b>
                <ul class="tight" style="margin-left:18px;">
                    <li>Select <b>Shop</b> and <b>Supplier</b>, enter an <b>RMA #</b>, then click <b>Save</b> to create the return.</li>
                    <li>Use the <b>Lines</b> box to add product variants and quantities being returned.</li>
                    <li>Filters above dropdowns are type-to-filter (autofill-style) for faster selection.</li>
                </ul>
            </div>

            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text text-darken-2" />

            <div class="row">

                <!-- LEFT: Header + Lines -->
                <div class="col s12 l5">

                    <!-- Header -->
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">assignment_return</i> Supplier Return</span>
                            <asp:HiddenField ID="HFId" runat="server" />

                            <div class="row tight">

                                <!-- Shop (dropdown + filter) -->
                                <div class="col s12">
                                    <div class="card-panel card-pad">
                                        <div class="input-field tight">
                                            <i class="material-icons prefix">search</i>
                                            <asp:TextBox ID="TxtShopFilter" runat="server" AutoPostBack="true" OnTextChanged="TxtShopFilter_TextChanged"></asp:TextBox>
                                            <label for="TxtShopFilter">Filter Shops</label>
                                            <span class="helper-text field-note">Type part of shop name or code</span>
                                        </div>
                                        <div class="input-field tight">
                                            <asp:DropDownList ID="DdlShop" runat="server" CssClass="browser-default"></asp:DropDownList>
                                            <label class="active" for="DdlShop">Shop *</label>
                                            <asp:RequiredFieldValidator ID="RFVShop" runat="server" ControlToValidate="DdlShop" InitialValue="" ErrorMessage="Shop is required." Display="Dynamic" />
                                        </div>
                                    </div>
                                </div>

                                <!-- Supplier (dropdown + filter) -->
                                <div class="col s12">
                                    <div class="card-panel card-pad">
                                        <div class="input-field tight">
                                            <i class="material-icons prefix">search</i>
                                            <asp:TextBox ID="TxtSupplierFilter" runat="server" AutoPostBack="true" OnTextChanged="TxtSupplierFilter_TextChanged"></asp:TextBox>
                                            <label for="TxtSupplierFilter">Filter Suppliers</label>
                                            <span class="helper-text field-note">Type name or code</span>
                                        </div>
                                        <div class="input-field tight">
                                            <asp:DropDownList ID="DdlSupplier" runat="server" CssClass="browser-default"></asp:DropDownList>
                                            <label class="active" for="DdlSupplier">Supplier *</label>
                                            <asp:RequiredFieldValidator ID="RFVSupplier" runat="server" ControlToValidate="DdlSupplier" InitialValue="" ErrorMessage="Supplier is required." Display="Dynamic" />
                                        </div>
                                    </div>
                                </div>

                                <!-- RMA -->
                                <div class="col s12">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtRma" runat="server" MaxLength="40" CssClass="validate"></asp:TextBox>
                                        <label for="TxtRma">RMA # *</label>
                                        <asp:RequiredFieldValidator ID="RFVRma" runat="server" ControlToValidate="TxtRma" ErrorMessage="RMA # is required." Display="Dynamic" />
                                        <span class="helper-text field-note">Unique per shop</span>
                                    </div>
                                </div>

                            </div>

                            <!-- Header actions & audit -->
                            <div class="card-action btn-row">
                                <asp:Button ID="BtnSave" runat="server" Text="Save" CssClass="btn" OnClick="BtnSave_Click" />
                                <asp:Button ID="BtnNew" runat="server" Text="New" CssClass="btn-flat" OnClick="BtnNew_Click" />
                                <asp:Button ID="BtnDelete" runat="server" Text="Delete" CssClass="btn red lighten-1" OnClick="BtnDelete_Click" />
                            </div>
                            <div class="grey-text">
                                <i class="material-icons tiny">access_time</i>
                                <asp:Label ID="LblCreated" runat="server" />
                            </div>
                        </div>
                    </div>

                    <!-- Lines -->
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">playlist_add</i> Lines</span>
                            <asp:HiddenField ID="HFLineId" runat="server" />

                            <div class="row tight">
                                <div class="col s12">
                                    <div class="input-field tight">
                                        <i class="material-icons prefix">search</i>
                                        <asp:TextBox ID="TxtVariantFilter" runat="server" AutoPostBack="true" OnTextChanged="TxtVariantFilter_TextChanged"></asp:TextBox>
                                        <label for="TxtVariantFilter">Find product/variant</label>
                                        <span class="helper-text field-note">Type product name, SKU, or barcode</span>
                                    </div>
                                    <div class="input-field tight">
                                        <asp:DropDownList ID="DdlVariant" runat="server" CssClass="browser-default"></asp:DropDownList>
                                        <label class="active" for="DdlVariant">Variant *</label>
                                        <asp:RequiredFieldValidator ID="RFVVar" runat="server" ControlToValidate="DdlVariant" InitialValue="" ErrorMessage="Variant required." Display="Dynamic" />
                                    </div>
                                </div>
                                <div class="col s12 m6">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtQty" runat="server"></asp:TextBox>
                                        <label for="TxtQty">Qty *</label>
                                        <asp:RequiredFieldValidator ID="RFVQty" runat="server" ControlToValidate="TxtQty" ErrorMessage="Qty required." Display="Dynamic" />
                                        <asp:RegularExpressionValidator ID="REVQty" runat="server" ControlToValidate="TxtQty" ValidationExpression="^\d+(\.\d{1,4})?$" ErrorMessage="Invalid quantity." Display="Dynamic" />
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

                <!-- RIGHT: Search + Grids -->
                <div class="col s12 l7">

                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">search</i> Find Returns</span>
                            <div class="row tight">
                                <div class="input-field col s12 m8">
                                    <i class="material-icons prefix">filter_alt</i>
                                    <asp:TextBox ID="TxtSearch" runat="server"></asp:TextBox>
                                    <label for="TxtSearch">Search by RMA / Shop / Supplier</label>
                                </div>
                                <div class="col s12">
                                    <asp:Button ID="BtnSearch" runat="server" Text="Search" CssClass="btn" OnClick="BtnSearch_Click" />
                                </div>
                            </div>

                            <div class="responsive-table">
                                <asp:GridView ID="GV" runat="server" CssClass="highlight striped" AutoGenerateColumns="False"
                                    DataKeyNames="SupplierReturnId" AllowPaging="true" PageSize="10"
                                    OnPageIndexChanging="GV_PageIndexChanging" OnSelectedIndexChanged="GV_SelectedIndexChanged">
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                        <asp:BoundField DataField="SupplierReturnId" HeaderText="ID" />
                                        <asp:BoundField DataField="ShopName" HeaderText="Shop" />
                                        <asp:BoundField DataField="SupplierName" HeaderText="Supplier" />
                                        <asp:BoundField DataField="RmaNumber" HeaderText="RMA #" />
                                        <asp:BoundField DataField="CreatedAtUtc" HeaderText="Created (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" />
                                    </Columns>
                                </asp:GridView>
                            </div>
                        </div>
                    </div>

                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">list_alt</i> Lines</span>
                            <div class="responsive-table">
                                <asp:GridView ID="GVLines" runat="server" CssClass="highlight striped" AutoGenerateColumns="False"
                                    DataKeyNames="SupplierReturnLineId" AllowPaging="true" PageSize="10"
                                    OnPageIndexChanging="GVLines_PageIndexChanging" OnSelectedIndexChanged="GVLines_SelectedIndexChanged">
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                        <asp:BoundField DataField="SupplierReturnLineId" HeaderText="LineId" />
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
                function afterAjax() { M.updateTextFields(); try { M.Tooltip.init(document.querySelectorAll('.tooltipped')); } catch (e) { } }
                document.addEventListener('DOMContentLoaded', afterAjax);
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(afterAjax);
            </script>

        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
