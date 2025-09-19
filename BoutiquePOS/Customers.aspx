<%@ Page Title="Customers" Language="C#" MasterPageFile="~/Site.master"
    AutoEventWireup="true" CodeBehind="Customers.aspx.cs" Inherits="BoutiquePOS.Customers" %>

<asp:Content ID="Head" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .mt-8{margin-top:8px}.mt-12{margin-top:12px}.mt-16{margin-top:16px}.mt-24{margin-top:24px}
        .val-msg{color:#d32f2f;font-size:.9rem}
        .table-wrap{overflow-x:auto}
        .search-row{display:flex;gap:12px;align-items:center}
        /* ensure icon + label never overlap after async postbacks */
        .input-field i.prefix { top: .75rem; }
        .input-field input[type=text], .input-field input[type=date], .input-field input[type=email] { margin-left: 3rem; }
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
                    <span class="card-title">Customer</span>

                    <asp:HiddenField ID="hfId" runat="server" />

                    <div class="row">
                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">person</i>
                            <asp:TextBox ID="txtFirstName" runat="server" CssClass="validate" MaxLength="80" />
                            <label for="txtFirstName">FirstName</label>
                            <asp:RequiredFieldValidator ID="rfvFirst" runat="server"
                                ControlToValidate="txtFirstName" CssClass="val-msg"
                                ErrorMessage="FirstName is required." />
                        </div>

                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">badge</i>
                            <asp:TextBox ID="txtLastName" runat="server" CssClass="validate" MaxLength="80" />
                            <label for="txtLastName">LastName</label>
                            <asp:RequiredFieldValidator ID="rfvLast" runat="server"
                                ControlToValidate="txtLastName" CssClass="val-msg"
                                ErrorMessage="LastName is required." />
                        </div>

                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">fingerprint</i>
                            <asp:TextBox ID="txtExternalRef" runat="server" CssClass="validate" MaxLength="60" />
                            <label for="txtExternalRef">ExternalRef</label>
                        </div>

                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">email</i>
                            <asp:TextBox ID="txtEmail" runat="server" CssClass="validate" MaxLength="120" TextMode="Email" />
                            <label for="txtEmail">Email</label>
                            <asp:RegularExpressionValidator ID="revEmail" runat="server"
                                ControlToValidate="txtEmail" CssClass="val-msg"
                                ValidationExpression="^[^@\s]+@[^@\s]+\.[^@\s]+$"
                                ErrorMessage="Enter a valid email or leave blank." />
                        </div>

                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">call</i>
                            <asp:TextBox ID="txtPhone" runat="server" CssClass="validate" MaxLength="50" />
                            <label for="txtPhone">Phone</label>
                        </div>

                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">cake</i>
                            <asp:TextBox ID="txtBirthDate" runat="server" CssClass="validate" TextMode="Date" />
                            <label for="txtBirthDate" class="active">BirthDate</label>
                            <asp:CompareValidator ID="cvBirthDate" runat="server"
                                ControlToValidate="txtBirthDate" CssClass="val-msg"
                                Operator="DataTypeCheck" Type="Date"
                                ErrorMessage="BirthDate must be a valid date or blank." />
                        </div>

                        <div class="col s12 mt-8">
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
                    <span class="card-title">Customers</span>

                    <div class="search-row">
                        <div class="input-field" style="flex:1">
                            <i class="material-icons prefix">search</i>
                            <asp:TextBox ID="txtSearch" runat="server" />
                            <label for="txtSearch">Search (name / email / phone / external ref)</label>
                        </div>
                        <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn"
                            OnClick="btnSearch_Click" CausesValidation="false" />
                    </div>

                    <div class="table-wrap mt-16">
                        <asp:GridView ID="gv" runat="server" CssClass="responsive-table highlight"
                            AutoGenerateColumns="False" AllowPaging="true" PageSize="10"
                            OnPageIndexChanging="gv_PageIndexChanging"
                            OnSelectedIndexChanged="gv_SelectedIndexChanged"
                            DataKeyNames="CustomerId">
                            <Columns>
                                <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                <asp:BoundField DataField="CustomerId" HeaderText="ID" ReadOnly="true" />
                                <asp:BoundField DataField="FirstName" HeaderText="FirstName" />
                                <asp:BoundField DataField="LastName" HeaderText="LastName" />
                                <asp:BoundField DataField="Email" HeaderText="Email" />
                                <asp:BoundField DataField="Phone" HeaderText="Phone" />
                                <asp:BoundField DataField="ExternalRef" HeaderText="ExternalRef" />
                                <asp:BoundField DataField="BirthDate" HeaderText="BirthDate" DataFormatString="{0:yyyy-MM-dd}" HtmlEncode="false" />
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
            if (typeof (Sys) !== 'undefined') {
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
                    try { M.updateTextFields(); } catch (e) { }
                });
            }
            document.addEventListener('DOMContentLoaded', function () {
                try { M.updateTextFields(); } catch (e) { }
            });
        })();
    </script>
</asp:Content>
