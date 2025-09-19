<%@ Page Title="Stock Transactions" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="StockTransactions.aspx.cs" Inherits="BoutiquePOS.StockTransactions" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .form-row{margin-bottom:12px}
        .tight{margin-bottom:8px}
        .card-pad{padding:12px}
        .btn-row{display:flex;gap:8px;flex-wrap:wrap}
        .field-note{margin-top:-8px;display:block}
        .panel-note{padding:10px 12px}
        .card-title i{margin-right:6px}
        .grid-wrap{overflow:auto}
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
                    <li>Pick <b>Shop</b>, then find a <b>Variant</b> using the type-to-filter box and dropdown.</li>
                    <li>Choose a <b>Txn Type</b> and enter <b>Qty Δ</b>. Use minus for decreases (e.g., -2).</li>
                    <li>Optionally set <b>Unit Cost</b>/<b>Unit Price</b> and a short <b>Note</b>. Click <b>Save</b>.</li>
                </ul>
            </div>

            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text text-darken-2" />

            <div class="row">

                <!-- LEFT: Editor -->
                <div class="col s12 l5">

                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">inventory_2</i> Stock Transaction</span>
                            <asp:HiddenField ID="HFId" runat="server" />

                            <!-- Shop -->
                            <div class="card-panel card-pad">
                                <div class="input-field tight">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="TxtShopFilter" runat="server" AutoPostBack="true" OnTextChanged="TxtShopFilter_TextChanged"></asp:TextBox>
                                    <label for="TxtShopFilter">Filter Shops</label>
                                    <span class="helper-text field-note">Type name or code</span>
                                </div>
                                <div class="input-field tight">
                                    <asp:DropDownList ID="DdlShop" runat="server" CssClass="browser-default"></asp:DropDownList>
                                    <label class="active" for="DdlShop">Shop *</label>
                                    <asp:RequiredFieldValidator ID="RFVShop" runat="server" ControlToValidate="DdlShop" InitialValue="" ErrorMessage="Shop required." Display="Dynamic" />
                                </div>
                            </div>

                            <!-- Variant -->
                            <div class="card-panel card-pad">
                                <div class="input-field tight">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="TxtVariantFilter" runat="server" AutoPostBack="true" OnTextChanged="TxtVariantFilter_TextChanged"></asp:TextBox>
                                    <label for="TxtVariantFilter">Find product/variant</label>
                                    <span class="helper-text field-note">Type product name, SKU or barcode</span>
                                </div>
                                <div class="input-field tight">
                                    <asp:DropDownList ID="DdlVariant" runat="server" CssClass="browser-default"></asp:DropDownList>
                                    <label class="active" for="DdlVariant">Variant *</label>
                                    <asp:RequiredFieldValidator ID="RFVVar" runat="server" ControlToValidate="DdlVariant" InitialValue="" ErrorMessage="Variant required." Display="Dynamic" />
                                </div>
                            </div>

                            <!-- Type + Qty -->
                            <div class="row tight">
                                <div class="col s12 m6">
                                    <div class="input-field">
                                        <asp:DropDownList ID="DdlType" runat="server" CssClass="browser-default">
                                            <asp:ListItem Text="ADJUSTMENT" Value="ADJUSTMENT" />
                                            <asp:ListItem Text="PURCHASE" Value="PURCHASE" />
                                            <asp:ListItem Text="SALE" Value="SALE" />
                                            <asp:ListItem Text="RETURN" Value="RETURN" />
                                            <asp:ListItem Text="TRANSFER_IN" Value="TRANSFER_IN" />
                                            <asp:ListItem Text="TRANSFER_OUT" Value="TRANSFER_OUT" />
                                            <asp:ListItem Text="SUPPLIER_RETURN" Value="SUPPLIER_RETURN" />
                                            <asp:ListItem Text="STOCKTAKE" Value="STOCKTAKE" />
                                        </asp:DropDownList>
                                        <label class="active" for="DdlType">Txn Type *</label>
                                    </div>
                                </div>
                                <div class="col s12 m6">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtQtyDelta" runat="server"></asp:TextBox>
                                        <label for="TxtQtyDelta">Qty Δ *</label>
                                        <asp:RequiredFieldValidator ID="RFVQty" runat="server" ControlToValidate="TxtQtyDelta" ErrorMessage="Quantity required." Display="Dynamic" />
                                        <asp:RegularExpressionValidator ID="REVQty" runat="server" ControlToValidate="TxtQtyDelta" ValidationExpression="^-?\d+(\.\d{1,4})?$" ErrorMessage="Use a number; minus allowed." Display="Dynamic" />
                                    </div>
                                </div>
                            </div>

                            <!-- Costs -->
                            <div class="row tight">
                                <div class="col s12 m6">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtUnitCost" runat="server"></asp:TextBox>
                                        <label for="TxtUnitCost">Unit Cost</label>
                                        <asp:RegularExpressionValidator ID="REVCost" runat="server" ControlToValidate="TxtUnitCost" ValidationExpression="^\d+(\.\d{1,4})?$" ErrorMessage="Invalid cost." Display="Dynamic" />
                                    </div>
                                </div>
                                <div class="col s12 m6">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtUnitPrice" runat="server"></asp:TextBox>
                                        <label for="TxtUnitPrice">Unit Price</label>
                                        <asp:RegularExpressionValidator ID="REVPrice" runat="server" ControlToValidate="TxtUnitPrice" ValidationExpression="^\d+(\.\d{1,4})?$" ErrorMessage="Invalid price." Display="Dynamic" />
                                    </div>
                                </div>
                            </div>

                            <!-- Optional references -->
                            <div class="row tight">
                                <div class="col s12 m6">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtRefTable" runat="server" MaxLength="50"></asp:TextBox>
                                        <label for="TxtRefTable">Ref Table</label>
                                    </div>
                                </div>
                                <div class="col s12 m6">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtRefId" runat="server"></asp:TextBox>
                                        <label for="TxtRefId">Ref Id</label>
                                        <asp:RegularExpressionValidator ID="REVRefId" runat="server" ControlToValidate="TxtRefId" ValidationExpression="^\d*$" ErrorMessage="Ref Id must be a number." Display="Dynamic" />
                                    </div>
                                </div>
                            </div>

                            <!-- Notes -->
                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtNotes" runat="server" TextMode="MultiLine" Rows="2" MaxLength="300"></asp:TextBox>
                                <label for="TxtNotes">Notes (max 300)</label>
                            </div>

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

                </div>

                <!-- RIGHT: Search + Grid -->
                <div class="col s12 l7">

                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">search</i> Find Transactions</span>

                            <div class="row tight">
                                <div class="input-field col s12 m6">
                                    <i class="material-icons prefix">filter_alt</i>
                                    <asp:TextBox ID="TxtSearch" runat="server"></asp:TextBox>
                                    <label for="TxtSearch">Search by shop / variant / notes</label>
                                </div>
                                <div class="input-field col s12 m6">
                                    <asp:DropDownList ID="DdlTypeFilter" runat="server" CssClass="browser-default">
                                        <asp:ListItem Text="-- any type --" Value="" />
                                        <asp:ListItem Text="ADJUSTMENT" Value="ADJUSTMENT" />
                                        <asp:ListItem Text="PURCHASE" Value="PURCHASE" />
                                        <asp:ListItem Text="SALE" Value="SALE" />
                                        <asp:ListItem Text="RETURN" Value="RETURN" />
                                        <asp:ListItem Text="TRANSFER_IN" Value="TRANSFER_IN" />
                                        <asp:ListItem Text="TRANSFER_OUT" Value="TRANSFER_OUT" />
                                        <asp:ListItem Text="SUPPLIER_RETURN" Value="SUPPLIER_RETURN" />
                                        <asp:ListItem Text="STOCKTAKE" Value="STOCKTAKE" />
                                    </asp:DropDownList>
                                    <label class="active" for="DdlTypeFilter">Type filter</label>
                                </div>
                                <div class="col s12">
                                    <asp:Button ID="BtnSearch" runat="server" Text="Search" CssClass="btn" OnClick="BtnSearch_Click" />
                                </div>
                            </div>

                            <div class="responsive-table grid-wrap">
                                <asp:GridView ID="GV" runat="server" CssClass="highlight striped" AutoGenerateColumns="False"
                                    DataKeyNames="StockTxnId" AllowPaging="true" PageSize="12"
                                    OnPageIndexChanging="GV_PageIndexChanging" OnSelectedIndexChanged="GV_SelectedIndexChanged">
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                        <asp:BoundField DataField="StockTxnId" HeaderText="ID" />
                                        <asp:BoundField DataField="ShopName" HeaderText="Shop" />
                                        <asp:BoundField DataField="VariantLabel" HeaderText="Variant" />
                                        <asp:BoundField DataField="TxnType" HeaderText="Type" />
                                        <asp:BoundField DataField="QtyDelta" HeaderText="Qty Δ" DataFormatString="{0:0.####}" />
                                        <asp:BoundField DataField="UnitCost" HeaderText="Cost" DataFormatString="{0:0.####}" />
                                        <asp:BoundField DataField="UnitPrice" HeaderText="Price" DataFormatString="{0:0.####}" />
                                        <asp:BoundField DataField="Notes" HeaderText="Notes" />
                                        <asp:BoundField DataField="CreatedAtUtc" HeaderText="Created (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" />
                                    </Columns>
                                </asp:GridView>
                            </div>
                        </div>
                    </div>

                </div>

            </div>

            <script type="text/javascript">
                function Toast(msg) { M.toast({ html: msg }); }
                function afterAjax(){ M.updateTextFields(); }
                document.addEventListener('DOMContentLoaded', afterAjax);
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(afterAjax);
            </script>

        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
