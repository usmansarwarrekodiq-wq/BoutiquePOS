<%@ Page Title="Products" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true"
    CodeBehind="Products.aspx.cs" Inherits="BoutiquePOS.Web.Products" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        /* Fix for Material Icons overlapping inputs when using prefix */
        .input-field .prefix { top: 0.5rem; }
        .input-field input.validate+label, .input-field textarea+label { left: 3rem; }
        .grid-search { margin-top: 8px; }
        .validation-summary ul { margin-left: 18px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />

    <asp:UpdatePanel ID="upMain" runat="server" ChildrenAsTriggers="true" UpdateMode="Conditional">
        <ContentTemplate>

            <!-- Quick help -->
            <div class="row">
                <div class="col s12 m7">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title">
                                <i class="material-icons left">help_outline</i>How to use
                            </span>
                            <ol class="grey-text text-darken-1" style="padding-left:18px">
                                <li>Fill <b>SKU</b>, <b>Name</b>, and (optional) <b>Brand</b> & <b>Default Tax</b>. Click <b>Save</b>.</li>
                                <li>Use the grid to <b>select-to-edit</b>. Search by SKU/Name.</li>
                                <li><b>SKU</b> must be unique. Deleting a product with existing variants/links will fail due to FK constraints.</li>
                                <li>After saving a product, manage its variants on <b>Product Variants</b>.</li>
                            </ol>
                            <small class="grey-text">Timestamps use UTC (SYSUTCDATETIME).</small>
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
                            <span class="card-title"><i class="material-icons left">inventory_2</i>Product</span>

                            <asp:HiddenField ID="hfProductId" runat="server" />

                            <div class="row">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">qr_code_2</i>
                                    <asp:TextBox ID="txtSKU" runat="server" CssClass="validate" MaxLength="50"></asp:TextBox>
                                    <asp:Label AssociatedControlID="txtSKU" runat="server" Text="SKU *"></asp:Label>
                                    <asp:RequiredFieldValidator ID="rfvSKU" runat="server" ControlToValidate="txtSKU"
                                        ErrorMessage="SKU is required." Display="Dynamic" CssClass="red-text text-darken-2" />
                                </div>
                            </div>

                            <div class="row">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">label</i>
                                    <asp:TextBox ID="txtName" runat="server" CssClass="validate" MaxLength="200"></asp:TextBox>
                                    <asp:Label AssociatedControlID="txtName" runat="server" Text="Name *"></asp:Label>
                                    <asp:RequiredFieldValidator ID="rfvName" runat="server" ControlToValidate="txtName"
                                        ErrorMessage="Name is required." Display="Dynamic" CssClass="red-text text-darken-2" />
                                </div>
                            </div>

                            <div class="row">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">branding_watermark</i>
                                    <asp:TextBox ID="txtBrand" runat="server" CssClass="validate" MaxLength="120"></asp:TextBox>
                                    <asp:Label AssociatedControlID="txtBrand" runat="server" Text="Brand"></asp:Label>
                                </div>
                            </div>

                            <div class="row">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">percent</i>
                                    <asp:DropDownList ID="ddlDefaultTaxRateId" runat="server" CssClass="browser-default"></asp:DropDownList>
                                    <label style="margin-left: 44px;">Default Tax Rate</label>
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
                                    <asp:Button ID="btnDelete" runat="server" Text="Delete" CssClass="btn red waves-effect" OnClick="btnDelete_Click" OnClientClick="return confirm('Delete this product?');" />
                                </div>
                            </div>
                        </div>
                    </div>
                </div>

                <div class="col s12 m7">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">view_list</i>Products</span>
                            <div class="row grid-search">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="txtSearch" runat="server" CssClass="validate" AutoPostBack="true" OnTextChanged="txtSearch_TextChanged"></asp:TextBox>
                                    <asp:Label AssociatedControlID="txtSearch" runat="server" Text="Search by SKU or Name"></asp:Label>
                                </div>
                            </div>

                            <div class="responsive-table">
                                <asp:GridView ID="gvProducts" runat="server" CssClass="striped highlight"
                                    AutoGenerateColumns="False" AllowPaging="True" PageSize="10"
                                    OnPageIndexChanging="gvProducts_PageIndexChanging"
                                    OnRowCommand="gvProducts_RowCommand" DataKeyNames="ProductId">
                                    <Columns>
                                        <asp:ButtonField CommandName="selectRow" Text="Select" ButtonType="Button" ControlStyle-CssClass="btn-flat" />
                                        <asp:BoundField DataField="ProductId" HeaderText="Id" />
                                        <asp:BoundField DataField="SKU" HeaderText="SKU" />
                                        <asp:BoundField DataField="Name" HeaderText="Name" />
                                        <asp:BoundField DataField="Brand" HeaderText="Brand" />
                                        <asp:BoundField DataField="DefaultTax" HeaderText="Default Tax" />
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
            <asp:AsyncPostBackTrigger ControlID="gvProducts" EventName="RowCommand" />
            <asp:AsyncPostBackTrigger ControlID="gvProducts" EventName="PageIndexChanging" />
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
