<%@ Page Title="Tax Rates" Language="C#" MasterPageFile="~/Site.master"
    AutoEventWireup="true" CodeBehind="TaxRates.aspx.cs" Inherits="BoutiquePOS.TaxRates" %>

<asp:Content ID="Head" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .mt-8{margin-top:8px}.mt-12{margin-top:12px}.mt-16{margin-top:16px}.mt-24{margin-top:24px}
        .val-msg{color:#d32f2f;font-size:.9rem}
        .table-wrap{overflow-x:auto}
        .search-row{display:flex;gap:12px;align-items:center}
        /* ensure icon + label never overlap after async postbacks */
        .input-field i.prefix { top: .75rem; }
        .input-field input[type=text], .input-field input[type=number], .select-wrapper input.select-dropdown { margin-left: 3rem; }
        .input-field label { left: 3rem; }
        .switch label .lever{margin:0 10px}
    </style>
</asp:Content>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />
    <asp:UpdatePanel ID="upMain" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <asp:ValidationSummary ID="vs" runat="server" CssClass="val-msg mt-12" />

            <!-- FORM CARD -->
            <div class="card">
                <div class="card-content">
                    <span class="card-title">Tax Rate</span>

                    <asp:HiddenField ID="hfId" runat="server" />

                    <div class="row">

                        <!-- Shop -->
                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">store</i>
                            <asp:DropDownList ID="ddlShop" runat="server" CssClass="browser-default" />
                            <label class="active" for="ddlShop">Shop</label>
                            <asp:RequiredFieldValidator ID="rfvShop" runat="server"
                                ControlToValidate="ddlShop" InitialValue=""
                                CssClass="val-msg" ErrorMessage="Shop is required." />
                        </div>

                        <!-- Name -->
                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">label</i>
                            <asp:TextBox ID="txtName" runat="server" CssClass="validate" MaxLength="80" />
                            <label for="txtName">Name</label>
                            <asp:RequiredFieldValidator ID="rfvName" runat="server"
                                ControlToValidate="txtName" CssClass="val-msg"
                                ErrorMessage="Name is required." />
                        </div>

                        <!-- RatePercent -->
                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">percent</i>
                            <asp:TextBox ID="txtRate" runat="server" CssClass="validate" />
                            <label for="txtRate">RatePercent (e.g. 15.0000)</label>
                            <asp:RegularExpressionValidator ID="revRate" runat="server"
                                ControlToValidate="txtRate" CssClass="val-msg"
                                ValidationExpression="^\d+(\.\d{1,4})?$"
                                ErrorMessage="Enter a number with up to 4 decimals." />
                            <asp:RequiredFieldValidator ID="rfvRate" runat="server"
                                ControlToValidate="txtRate" CssClass="val-msg"
                                ErrorMessage="RatePercent is required." />
                        </div>

                        <!-- Active -->
                        <div class="col s12 m6 mt-8">
                            <div class="switch">
                                <label>
                                    <i class="material-icons" style="vertical-align:middle">toggle_off</i>
                                    Inactive
                                    <asp:CheckBox ID="chkIsActive" runat="server" />
                                    <span class="lever"></span>
                                    Active
                                    <i class="material-icons" style="vertical-align:middle">toggle_on</i>
                                </label>
                            </div>
                        </div>
                    </div>

                    <div class="mt-16">
                        <asp:Button ID="btnSave" runat="server" CssClass="btn waves-effect"
                            Text="Save" OnClick="btnSave_Click" />
                        <asp:Button ID="btnNew" runat="server" CssClass="btn-flat waves-effect"
                            Text="New" OnClick="btnNew_Click" CausesValidation="false" />
                        <asp:Button ID="btnDelete" runat="server" CssClass="btn red waves-effect"
                            Text="Delete" OnClick="btnDelete_Click" CausesValidation="false" />
                        <asp:Label ID="lblMsg" runat="server" CssClass="val-msg mt-12" />
                    </div>
                </div>
            </div>

            <!-- GRID CARD (BOTTOM) -->
            <div class="card mt-16">
                <div class="card-content">
                    <span class="card-title">Tax Rates</span>

                    <div class="search-row">
                        <div class="input-field" style="flex:1">
                            <i class="material-icons prefix">search</i>
                            <asp:TextBox ID="txtSearch" runat="server" />
                            <label for="txtSearch">Search (shop, name)</label>
                        </div>
                        <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn"
                            OnClick="btnSearch_Click" CausesValidation="false" />
                    </div>

                    <div class="table-wrap mt-16">
                        <asp:GridView ID="gv" runat="server" CssClass="responsive-table highlight"
                            AutoGenerateColumns="False" AllowPaging="true" PageSize="10"
                            OnPageIndexChanging="gv_PageIndexChanging"
                            OnSelectedIndexChanged="gv_SelectedIndexChanged"
                            DataKeyNames="TaxRateId">
                            <Columns>
                                <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                <asp:BoundField DataField="TaxRateId" HeaderText="ID" ReadOnly="true" />
                                <asp:BoundField DataField="ShopName" HeaderText="Shop" />
                                <asp:BoundField DataField="Name" HeaderText="Name" />
                                <asp:BoundField DataField="RatePercent" HeaderText="RatePercent" DataFormatString="{0:0.####}" HtmlEncode="false" />
                                <asp:CheckBoxField DataField="IsActive" HeaderText="Active" />
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>
            </div>

        </ContentTemplate>
    </asp:UpdatePanel>

    <script>
        (function () {
            function initMaterialize() {
                try {
                    M.updateTextFields();
                    var elems = document.querySelectorAll('select');
                    if (M.FormSelect) { M.FormSelect.init(elems); }
                } catch (e) { }
            }
            if (typeof (Sys) !== 'undefined') {
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(initMaterialize);
            }
            document.addEventListener('DOMContentLoaded', initMaterialize);
        })();
    </script>
</asp:Content>
