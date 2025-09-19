<%@ Page Title="Product Variants" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true"
    CodeBehind="ProductVariants.aspx.cs" Inherits="BoutiquePOS.Web.ProductVariants" %>

<asp:Content ID="Head" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .input-field .prefix { top: 0.5rem; }
        .input-field input.validate+label { left: 3rem; }
        .grid-search { margin-top: 8px; }
    </style>
</asp:Content>

<asp:Content ID="Body" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />

    <asp:UpdatePanel ID="upMain" runat="server" ChildrenAsTriggers="true" UpdateMode="Conditional">
        <ContentTemplate>

            <!-- Quick help -->
            <div class="row">
                <div class="col s12 m7">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">help_outline</i>How to use</span>
                            <ol class="grey-text text-darken-1" style="padding-left:18px">
                                <li>Select a <b>Product</b> first (autofill supported as you type).</li>
                                <li>Enter <b>Variant SKU</b> and (optional) <b>Barcode</b>. Prices are required.</li>
                                <li>Use the grid to <b>select-to-edit</b>; use search to filter by product, SKU or barcode.</li>
                                <li>Barcode (if present) must be unique. Variant SKU must be unique within the product.</li>
                            </ol>
                            <small class="grey-text">Only required fields are shown per schema.</small>
                        </div>
                    </div>
                </div>
            </div>

            <asp:ValidationSummary ID="vs1" runat="server" CssClass="validation-summary card-panel red lighten-5"
                HeaderText="Please fix the following:" DisplayMode="BulletList" />

            <div class="row">
                <div class="col s12 m5">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">category</i>Variant</span>

                            <asp:HiddenField ID="hfVariantId" runat="server" />

                            <div class="row">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">inventory_2</i>
                                    <asp:DropDownList ID="ddlProductId" runat="server" CssClass="browser-default"></asp:DropDownList>
                                    <label style="margin-left:44px;">Product *</label>
                                    <asp:RequiredFieldValidator ID="rfvProduct" runat="server" ControlToValidate="ddlProductId"
                                        InitialValue="" ErrorMessage="Product is required." CssClass="red-text text-darken-2" />
                                </div>
                            </div>

                            <div class="row">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">qr_code</i>
                                    <asp:TextBox ID="txtVariantSku" runat="server" CssClass="validate" MaxLength="60"></asp:TextBox>
                                    <asp:Label AssociatedControlID="txtVariantSku" runat="server" Text="Variant SKU *"></asp:Label>
                                    <asp:RequiredFieldValidator ID="rfvVariantSku" runat="server" ControlToValidate="txtVariantSku"
                                        ErrorMessage="Variant SKU is required." CssClass="red-text text-darken-2" />
                                </div>
                            </div>

                            <div class="row">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">view_week</i>
                                    <asp:TextBox ID="txtBarcode" runat="server" CssClass="validate" MaxLength="80"></asp:TextBox>
                                    <asp:Label AssociatedControlID="txtBarcode" runat="server" Text="Barcode"></asp:Label>
                                </div>
                            </div>

                            <div class="row">
                                <div class="input-field col s6">
                                    <i class="material-icons prefix">sell</i>
                                    <asp:TextBox ID="txtBasePrice" runat="server" CssClass="validate" TextMode="SingleLine"></asp:TextBox>
                                    <asp:Label AssociatedControlID="txtBasePrice" runat="server" Text="Base Price *"></asp:Label>
                                    <asp:RequiredFieldValidator ID="rfvBasePrice" runat="server" ControlToValidate="txtBasePrice"
                                        ErrorMessage="Base Price required." CssClass="red-text text-darken-2" />
                                </div>
                                <div class="input-field col s6">
                                    <i class="material-icons prefix">attach_money</i>
                                    <asp:TextBox ID="txtCostPrice" runat="server" CssClass="validate" TextMode="SingleLine"></asp:TextBox>
                                    <asp:Label AssociatedControlID="txtCostPrice" runat="server" Text="Cost Price *"></asp:Label>
                                    <asp:RequiredFieldValidator ID="rfvCostPrice" runat="server" ControlToValidate="txtCostPrice"
                                        ErrorMessage="Cost Price required." CssClass="red-text text-darken-2" />
                                </div>
                            </div>

                            <div class="row" style="margin-top:10px">
                                <div class="switch col s12">
                                    <label>
                                        Inactive
                                        <asp:CheckBox ID="chkIsActive" runat="server" />
                                        <span class="lever"></span>
                                        Active
                                    </label>
                                </div>
                            </div>

                            <div class="row" style="margin-top:16px">
                                <div class="col s12 right-align">
                                    <asp:Button ID="btnSave" runat="server" Text="Save" CssClass="btn waves-effect" OnClick="btnSave_Click" />
                                    <asp:Button ID="btnNew" runat="server" Text="New" CssClass="btn-flat" OnClick="btnNew_Click" CausesValidation="false" />
                                    <asp:Button ID="btnDelete" runat="server" Text="Delete" CssClass="btn red waves-effect" OnClick="btnDelete_Click" OnClientClick="return confirm('Delete this variant?');" />
                                </div>
                            </div>
                        </div>
                    </div>
                </div>

                <div class="col s12 m7">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">view_list</i>Variants</span>
                            <div class="row grid-search">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="txtSearch" runat="server" CssClass="validate" AutoPostBack="true" OnTextChanged="txtSearch_TextChanged"></asp:TextBox>
                                    <asp:Label AssociatedControlID="txtSearch" runat="server" Text="Search by Product, Variant SKU or Barcode"></asp:Label>
                                </div>
                            </div>

                            <div class="responsive-table">
                                <asp:GridView ID="gvVariants" runat="server" CssClass="striped highlight"
                                    AutoGenerateColumns="False" AllowPaging="True" PageSize="10"
                                    OnPageIndexChanging="gvVariants_PageIndexChanging"
                                    OnRowCommand="gvVariants_RowCommand" DataKeyNames="VariantId">
                                    <Columns>
                                        <asp:ButtonField CommandName="selectRow" Text="Select" ButtonType="Button" ControlStyle-CssClass="btn-flat" />
                                        <asp:BoundField DataField="VariantId" HeaderText="Id" />
                                        <asp:BoundField DataField="ProductName" HeaderText="Product" />
                                        <asp:BoundField DataField="VariantSku" HeaderText="Variant SKU" />
                                        <asp:BoundField DataField="Barcode" HeaderText="Barcode" />
                                        <asp:BoundField DataField="BasePrice" HeaderText="Base Price" />
                                        <asp:BoundField DataField="CostPrice" HeaderText="Cost Price" />
                                        <asp:CheckBoxField DataField="IsActive" HeaderText="Active" />
                                    </Columns>
                                </asp:GridView>
                            </div>
                        </div>
                    </div>
                </div>
            </div>

        </ContentTemplate>
        <Triggers>
            <asp:AsyncPostBackTrigger ControlID="btnSave" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="btnNew" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="btnDelete" EventName="Click" />
            <asp:AsyncPostBackTrigger ControlID="txtSearch" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="gvVariants" EventName="RowCommand" />
            <asp:AsyncPostBackTrigger ControlID="gvVariants" EventName="PageIndexChanging" />
        </Triggers>
    </asp:UpdatePanel>

    <script type="text/javascript">
        function Toast(msg) { M.toast({ html: msg }); }
        function initM() {
            M.updateTextFields();
            var elems = document.querySelectorAll('select');
            M.FormSelect.init(elems);
        }
        if (Sys && Sys.WebForms) {
            var prm = Sys.WebForms.PageRequestManager.getInstance();
            prm.add_endRequest(function () { initM(); });
        }
        document.addEventListener('DOMContentLoaded', function () { initM(); });
    </script>
</asp:Content>
