<%@ Page Title="Users" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="Users.aspx.cs" Inherits="BoutiquePOS.Users" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>.form-row{margin-bottom:12px}.chip-list{margin-top:10px}</style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="SMP" runat="server" />
    <asp:UpdatePanel ID="UP1" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text text-darken-2" />

            <div class="row">
                <!-- User form -->
                <div class="col s12 l5">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">person</i> User</span>
                            <asp:HiddenField ID="HFId" runat="server" />

                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtUsername" runat="server" MaxLength="60" CssClass="validate"></asp:TextBox>
                                <label for="TxtUsername">Username *</label>
                                <asp:RequiredFieldValidator ID="RFVUser" runat="server" ControlToValidate="TxtUsername" ErrorMessage="Username required." Display="Dynamic" />
                            </div>

                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtPassword" runat="server" TextMode="Password" CssClass="validate"></asp:TextBox>
                                <label for="TxtPassword">Password (set/reset)</label>
                            </div>

                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtFirst" runat="server" MaxLength="60" CssClass="validate"></asp:TextBox>
                                <label for="TxtFirst">First Name *</label>
                                <asp:RequiredFieldValidator ID="RFVFirst" runat="server" ControlToValidate="TxtFirst" ErrorMessage="First name required." Display="Dynamic" />
                            </div>

                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtLast" runat="server" MaxLength="60" CssClass="validate"></asp:TextBox>
                                <label for="TxtLast">Last Name *</label>
                                <asp:RequiredFieldValidator ID="RFVLast" runat="server" ControlToValidate="TxtLast" ErrorMessage="Last name required." Display="Dynamic" />
                            </div>

                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtEmail" runat="server" MaxLength="120" CssClass="validate"></asp:TextBox>
                                <label for="TxtEmail">Email</label>
                            </div>

                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtPhone" runat="server" MaxLength="50" CssClass="validate"></asp:TextBox>
                                <label for="TxtPhone">Phone</label>
                            </div>

                            <div class="switch form-row">
                                <label>Blocked
                                    <asp:CheckBox ID="ChkBlocked" runat="server" />
                                    <span class="lever"></span>
                                </label>
                            </div>

                            <div class="form-row">
                                <asp:Button ID="BtnSave" runat="server" Text="Save" CssClass="btn" OnClick="BtnSave_Click" />
                                <asp:Button ID="BtnNew" runat="server" Text="New" CssClass="btn-flat" OnClick="BtnNew_Click" />
                                <asp:Button ID="BtnDelete" runat="server" Text="Delete" CssClass="btn red lighten-1" OnClick="BtnDelete_Click" />
                            </div>
                        </div>
                    </div>
                </div>

                <!-- Users grid + search with autocomplete -->
                <div class="col s12 l7">
                    <div class="card">
                        <div class="card-content">
                            <div class="row" style="margin-bottom:0;">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">search</i>
                                    <!-- Text search with Materialize autocomplete (populated from server) -->
                                    <asp:TextBox ID="TxtSearch" runat="server"></asp:TextBox>
                                    <label for="TxtSearch">Search by username/name/phone</label>
                                </div>
                                <div class="col s12">
                                    <asp:Button ID="BtnSearch" runat="server" Text="Search" CssClass="btn" OnClick="BtnSearch_Click" />
                                </div>
                            </div>

                            <div class="responsive-table">
                                <asp:GridView ID="GV" runat="server" CssClass="highlight striped" AutoGenerateColumns="False"
                                    DataKeyNames="UserId" AllowPaging="true" PageSize="10"
                                    OnPageIndexChanging="GV_PageIndexChanging" OnSelectedIndexChanged="GV_SelectedIndexChanged">
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                        <asp:BoundField DataField="UserId" HeaderText="ID" />
                                        <asp:BoundField DataField="Username" HeaderText="Username" />
                                        <asp:BoundField DataField="FullName" HeaderText="Name" />
                                        <asp:BoundField DataField="Email" HeaderText="Email" />
                                        <asp:BoundField DataField="Phone" HeaderText="Phone" />
                                        <asp:CheckBoxField DataField="IsBlocked" HeaderText="Blocked" />
                                    </Columns>
                                </asp:GridView>
                            </div>
                        </div>
                    </div>

                    <!-- Shop Role assignment -->
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">account_tree</i> Shop Roles</span>

                            <div class="row" style="margin-bottom:0;">
                                <div class="input-field col s12 m5">
                                    <asp:DropDownList ID="DdlShop" runat="server" CssClass="browser-default"></asp:DropDownList>
                                    <label class="active" for="DdlShop">Shop *</label>
                                </div>
                                <div class="input-field col s12 m5">
                                    <asp:DropDownList ID="DdlRole" runat="server" CssClass="browser-default"></asp:DropDownList>
                                    <label class="active" for="DdlRole">Role *</label>
                                </div>
                                <div class="col s12 m2" style="margin-top:10px;">
                                    <asp:Button ID="BtnAddUserRole" runat="server" Text="Add" CssClass="btn" OnClick="BtnAddUserRole_Click" />
                                </div>
                            </div>

                            <div class="responsive-table">
                                <asp:GridView ID="GVUserRoles" runat="server" CssClass="highlight striped" AutoGenerateColumns="False"
                                    DataKeyNames="Key" AllowPaging="true" PageSize="10"
                                    OnPageIndexChanging="GVUserRoles_PageIndexChanging">
                                    <Columns>
                                        <asp:BoundField DataField="Key" HeaderText="Key" />
                                        <asp:BoundField DataField="ShopName" HeaderText="Shop" />
                                        <asp:BoundField DataField="RoleCode" HeaderText="Role" />
                                        <asp:CommandField ShowSelectButton="true" SelectText="Select" />
                                    </Columns>
                                </asp:GridView>
                            </div>

                            <div class="right-align" style="margin-top:10px;">
                                <asp:Button ID="BtnRemoveUserRole" runat="server" Text="Remove Selected" CssClass="btn red lighten-1" OnClick="BtnRemoveUserRole_Click" />
                            </div>
                        </div>
                    </div>
                </div>
            </div>

            <!-- Materialize helpers -->
            <script type="text/javascript">
                function Toast(msg) { M.toast({ html: msg }); }
                // Autocomplete data injected from server into window._userSearch (see code-behind)
                function bindAutocomplete() {
                    try {
                        var el = document.getElementById('<%= TxtSearch.ClientID %>');
                        var inst = M.Autocomplete.init(el, { data: (window._userSearch || {}), minLength: 1 });
                    } catch (e) {}
                }
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
                    M.updateTextFields(); bindAutocomplete();
                });
                document.addEventListener('DOMContentLoaded', function () { M.updateTextFields(); bindAutocomplete(); });
            </script>
        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
