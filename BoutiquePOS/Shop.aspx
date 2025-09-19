<%@ Page Title="Shops" Language="C#" MasterPageFile="~/Site.master"
    AutoEventWireup="true" CodeFile="Shop.aspx.cs" Inherits="BoutiquePOS.Shop" %>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />

    <style>
        .mt-16{margin-top:16px} .mt-24{margin-top:24px} .mb-0{margin-bottom:0}
        .val-msg { color:#d32f2f; font-size:.9rem; }
        .chips .input { width:auto; }
        .table-wrap { overflow-x:auto; }
        /* Make WebForms validators play nice with Materialize */
        .input-field .asp-validation { display:block; margin-top:4px; color:#d32f2f; }
    </style>

    <div class="container">
        <div class="row">
            <div class="col s12">
                <h5 class="mb-0">Shop (Create / Edit)</h5>
                <span class="grey-text text-darken-1">Manage locations, currency, and contact info</span>
            </div>
        </div>

        <asp:UpdatePanel ID="UpMain" runat="server">
            <ContentTemplate>

                <asp:HiddenField ID="hfShopId" runat="server" />

                <div class="row mt-16">
                    <!-- Left column -->
                    <div class="col s12 m6">

                        <div class="input-field">
                            <asp:TextBox ID="txtCode" runat="server" MaxLength="20" CssClass="validate" />
                            <label for="txtCode">Code *</label>
                            <asp:RequiredFieldValidator runat="server" ControlToValidate="txtCode"
                                ErrorMessage="Code is required" CssClass="asp-validation" ValidationGroup="save" Display="Dynamic" />
                        </div>

                        <div class="input-field">
                            <asp:TextBox ID="txtName" runat="server" MaxLength="120" CssClass="validate" />
                            <label for="txtName">Name *</label>
                            <asp:RequiredFieldValidator runat="server" ControlToValidate="txtName"
                                ErrorMessage="Name is required" CssClass="asp-validation" ValidationGroup="save" Display="Dynamic" />
                        </div>

                        <div class="input-field">
                            <asp:TextBox ID="txtAddress1" runat="server" MaxLength="200" CssClass="validate" />
                            <label for="txtAddress1">Address Line 1</label>
                        </div>

                        <div class="input-field">
                            <asp:TextBox ID="txtAddress2" runat="server" MaxLength="200" CssClass="validate" />
                            <label for="txtAddress2">Address Line 2</label>
                        </div>

                        <div class="row">
                            <div class="col s12 m6">
                                <div class="input-field">
                                    <asp:TextBox ID="txtCity" runat="server" MaxLength="100" CssClass="validate" />
                                    <label for="txtCity">City</label>
                                </div>
                            </div>
                            <div class="col s12 m6">
                                <div class="input-field">
                                    <asp:TextBox ID="txtState" runat="server" MaxLength="100" CssClass="validate" />
                                    <label for="txtState">State/Province</label>
                                </div>
                            </div>
                        </div>

                        <div class="row">
                            <div class="col s12 m6">
                                <div class="input-field">
                                    <asp:TextBox ID="txtPostal" runat="server" MaxLength="20" CssClass="validate" />
                                    <label for="txtPostal">Postal Code</label>
                                </div>
                            </div>
                            <div class="col s12 m6">
                                <div class="input-field">
                                    <asp:TextBox ID="txtCountry" runat="server" MaxLength="100" CssClass="validate" />
                                    <label for="txtCountry">Country</label>
                                </div>
                            </div>
                        </div>
                    </div>

                    <!-- Right column -->
                    <div class="col s12 m6">

                        <div class="row">
                            <div class="col s12 m6">
                                <div class="input-field">
                                    <asp:TextBox ID="txtCurrency" runat="server" MaxLength="3" CssClass="validate" />
                                    <label for="txtCurrency">Currency Code *</label>
                                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtCurrency"
                                        ErrorMessage="Currency is required" CssClass="asp-validation" ValidationGroup="save" Display="Dynamic" />
                                </div>
                            </div>
                            <div class="col s12 m6">
                                <div class="input-field">
                                    <asp:TextBox ID="txtPhone" runat="server" MaxLength="50" CssClass="validate" />
                                    <label for="txtPhone">Phone</label>
                                </div>
                            </div>
                        </div>

                        <div class="input-field">
                            <asp:TextBox ID="txtEmail" runat="server" MaxLength="120" CssClass="validate" />
                            <label for="txtEmail">Email</label>
                        </div>

                        <div class="row mt-16">
                            <div class="col s12 m6">
                                <div class="switch">
                                    <label>
                                        Tax Exclusive
                                        <asp:CheckBox ID="chkTaxInclusive" runat="server" />
                                        <span class="lever"></span>
                                        Tax Inclusive
                                    </label>
                                </div>
                            </div>
                            <div class="col s12 m6">
                                <div class="switch">
                                    <label>
                                        Inactive
                                        <asp:CheckBox ID="chkIsActive" runat="server" Checked="true" />
                                        <span class="lever"></span>
                                        Active
                                    </label>
                                </div>
                            </div>
                        </div>

                        <div class="mt-24">
                            <asp:Button ID="btnSave" runat="server" Text="Save"
                                CssClass="btn waves-effect waves-light" OnClick="btnSave_Click" ValidationGroup="save" />
                            <asp:Button ID="btnNew" runat="server" Text="New"
                                CssClass="btn-flat" CausesValidation="false" OnClick="btnNew_Click" />
                            <asp:Button ID="btnDelete" runat="server" Text="Delete"
                                CssClass="btn red darken-1 waves-effect" CausesValidation="false" OnClick="btnDelete_Click" />
                            <asp:Label ID="lblMsg" runat="server" CssClass="val-msg" />
                        </div>
                    </div>
                </div>

                <div class="row mt-24">
                    <div class="col s12">
                        <div class="input-field">
                            <asp:TextBox ID="txtSearch" runat="server" />
                            <label for="txtSearch">Search name or code…</label>
                        </div>
                        <asp:Button ID="btnSearch" runat="server" Text="Search"
                            CssClass="btn-small waves-effect" CausesValidation="false" OnClick="btnSearch_Click" />
                    </div>
                </div>

                <div class="row">
                    <div class="col s12 table-wrap">
                        <asp:GridView ID="gvShops" runat="server" AutoGenerateColumns="false" DataKeyNames="ShopId"
                            CssClass="striped highlight responsive-table"
                            OnSelectedIndexChanged="gvShops_SelectedIndexChanged" AllowPaging="true" PageSize="10">
                            <Columns>
                                <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                <asp:BoundField DataField="ShopId" HeaderText="ID" ReadOnly="true" />
                                <asp:BoundField DataField="Code" HeaderText="Code" />
                                <asp:BoundField DataField="Name" HeaderText="Name" />
                                <asp:CheckBoxField DataField="TaxInclusive" HeaderText="Tax Incl." />
                                <asp:CheckBoxField DataField="IsActive" HeaderText="Active" />
                                <asp:BoundField DataField="CurrencyCode" HeaderText="Currency" />
                                <asp:BoundField DataField="City" HeaderText="City" />
                                <asp:BoundField DataField="Email" HeaderText="Email" />
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>

            </ContentTemplate>
        </asp:UpdatePanel>
    </div>

    <script>
        // Ensure Materialize labels float after partial postbacks
        (function () {
            if (typeof (Sys) !== 'undefined') {
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
                    M.updateTextFields();
                });
            }
            document.addEventListener('DOMContentLoaded', function () {
                M.updateTextFields();
            });
        })();
    </script>
</asp:Content>
