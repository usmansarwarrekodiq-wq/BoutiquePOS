<%@ Page Title="Receipt Templates" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="ReceiptTemplates.aspx.cs" Inherits="BoutiquePOS.ReceiptTemplates" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .form-row{margin-bottom:12px}
        .tight{margin-bottom:8px}
        .card-pad{padding:12px}
        .btn-row{display:flex;gap:8px;flex-wrap:wrap}
        .field-note{margin-top:-8px;display:block}
        .panel-note{padding:10px 12px}
        .grid-wrap{overflow:auto}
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
                    <li>Select a <b>Shop</b>, give the template a <b>Name</b>, paste <b>Template HTML</b>, and set <b>Default</b> if you want this used by default.</li>
                    <li>Header fields (name, address, phone, tax #) and footer/thanks text are printed above/below the main template.</li>
                    <li>You can <b>upload a logo</b> (optional) or clear it using the checkbox.</li>
                </ul>
            </div>

            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text text-darken-2" />

            <div class="row">

                <!-- LEFT: Editor -->
                <div class="col s12 l5">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">receipt</i> Receipt Template</span>

                            <asp:HiddenField ID="HFId" runat="server" />

                            <!-- Shop selector (type-to-filter + dropdown) -->
                            <div class="card-panel card-pad">
                                <div class="input-field tight">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="TxtShopFilter" runat="server" AutoPostBack="true" OnTextChanged="TxtShopFilter_TextChanged"></asp:TextBox>
                                    <label for="TxtShopFilter">Filter Shops</label>
                                    <span class="helper-text field-note">Type name/code to filter</span>
                                </div>
                                <div class="input-field tight">
                                    <asp:DropDownList ID="DdlShop" runat="server" CssClass="browser-default"></asp:DropDownList>
                                    <label class="active" for="DdlShop">Shop *</label>
                                    <asp:RequiredFieldValidator ID="RFVShop" runat="server" ControlToValidate="DdlShop" InitialValue="" ErrorMessage="Shop required." Display="Dynamic" />
                                </div>
                            </div>

                            <!-- Name + Default -->
                            <div class="row tight">
                                <div class="col s12 m8">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtName" runat="server" MaxLength="120"></asp:TextBox>
                                        <label for="TxtName">Template Name *</label>
                                        <asp:RequiredFieldValidator ID="RFVName" runat="server" ControlToValidate="TxtName" ErrorMessage="Name required." Display="Dynamic" />
                                    </div>
                                </div>
                                <div class="col s12 m4" style="margin-top:16px">
                                    <label>
                                        <asp:CheckBox ID="ChkIsDefault" runat="server" />
                                        <span>Default</span>
                                    </label>
                                </div>
                            </div>

                            <!-- Header info -->
                            <div class="row tight">
                                <div class="col s12">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtHeaderName" runat="server" MaxLength="120"></asp:TextBox>
                                        <label for="TxtHeaderName">Header Name *</label>
                                        <asp:RequiredFieldValidator ID="RFVHeader" runat="server" ControlToValidate="TxtHeaderName" ErrorMessage="Header name required." Display="Dynamic" />
                                    </div>
                                </div>
                                <div class="col s12">
                                    <div class="input-field tight">
                                        <asp:TextBox ID="TxtAddr1" runat="server" MaxLength="200"></asp:TextBox>
                                        <label for="TxtAddr1">Address Line 1</label>
                                    </div>
                                    <div class="input-field tight">
                                        <asp:TextBox ID="TxtAddr2" runat="server" MaxLength="200"></asp:TextBox>
                                        <label for="TxtAddr2">Address Line 2</label>
                                    </div>
                                </div>
                                <div class="col s12 m6">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtPhone" runat="server" MaxLength="50"></asp:TextBox>
                                        <label for="TxtPhone">Phone</label>
                                    </div>
                                </div>
                                <div class="col s12 m6">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtTaxReg" runat="server" MaxLength="60"></asp:TextBox>
                                        <label for="TxtTaxReg">Tax Reg #</label>
                                    </div>
                                </div>
                                <div class="col s12">
                                    <div class="input-field tight">
                                        <asp:TextBox ID="TxtFooter" runat="server" MaxLength="300"></asp:TextBox>
                                        <label for="TxtFooter">Footer Text</label>
                                    </div>
                                    <div class="input-field tight">
                                        <asp:TextBox ID="TxtThanks" runat="server" MaxLength="120"></asp:TextBox>
                                        <label for="TxtThanks">Thanks Text</label>
                                    </div>
                                </div>
                            </div>

                            <!-- Template HTML -->
                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtTemplateHtml" runat="server" TextMode="MultiLine" Rows="8"></asp:TextBox>
                                <label for="TxtTemplateHtml">Template HTML *</label>
                                <asp:RequiredFieldValidator ID="RFVHtml" runat="server" ControlToValidate="TxtTemplateHtml" ErrorMessage="Template HTML required." Display="Dynamic" />
                                <span class="helper-text">Use placeholders from your renderer as needed.</span>
                            </div>

                            <!-- Logo -->
                            <div class="card-panel card-pad">
                                <div class="row tight">
                                    <div class="col s12 m8">
                                        <asp:FileUpload ID="FULogo" runat="server" />
                                        <span class="helper-text field-note">Upload PNG/JPG (optional)</span>
                                    </div>
                                    <div class="col s12 m4" style="margin-top:8px">
                                        <label>
                                            <asp:CheckBox ID="ChkClearLogo" runat="server" />
                                            <span>Clear existing logo</span>
                                        </label>
                                    </div>
                                </div>
                            </div>

                            <div class="card-action btn-row">
                                <asp:Button ID="BtnSave" runat="server" Text="Save" CssClass="btn" OnClick="BtnSave_Click" />
                                <asp:Button ID="BtnNew" runat="server" Text="New" CssClass="btn-flat" OnClick="BtnNew_Click" />
                                <asp:Button ID="BtnDelete" runat="server" Text="Delete" CssClass="btn red lighten-1" OnClick="BtnDelete_Click" />
                            </div>

                            <div class="grey-text">
                                <i class="material-icons tiny">access_time</i>
                                <asp:Label ID="LblAudit" runat="server" />
                            </div>

                        </div>
                    </div>
                </div>

                <!-- RIGHT: Search + Grid -->
                <div class="col s12 l7">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">search</i> Find Templates</span>

                            <div class="row tight">
                                <div class="input-field col s12 m8">
                                    <i class="material-icons prefix">filter_alt</i>
                                    <asp:TextBox ID="TxtSearch" runat="server"></asp:TextBox>
                                    <label for="TxtSearch">Search by shop/name/header/phone</label>
                                </div>
                                <div class="col s12 m4">
                                    <asp:Button ID="BtnSearch" runat="server" Text="Search" CssClass="btn" OnClick="BtnSearch_Click" />
                                </div>
                            </div>

                            <div class="responsive-table grid-wrap">
                                <asp:GridView ID="GV" runat="server" CssClass="highlight striped" AutoGenerateColumns="False"
                                    DataKeyNames="ReceiptTemplateId" AllowPaging="true" PageSize="12"
                                    OnPageIndexChanging="GV_PageIndexChanging" OnSelectedIndexChanged="GV_SelectedIndexChanged">
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                        <asp:BoundField DataField="ReceiptTemplateId" HeaderText="ID" />
                                        <asp:BoundField DataField="ShopName" HeaderText="Shop" />
                                        <asp:BoundField DataField="Name" HeaderText="Name" />
                                        <asp:CheckBoxField DataField="IsDefault" HeaderText="Default" />
                                        <asp:BoundField DataField="HeaderName" HeaderText="Header" />
                                        <asp:BoundField DataField="Phone" HeaderText="Phone" />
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
                function afterAjax() { M.updateTextFields(); }
                document.addEventListener('DOMContentLoaded', afterAjax);
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(afterAjax);
            </script>

        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
