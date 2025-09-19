<%@ Page Title="" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="Suppliers.aspx.cs" Inherits="BoutiquePOS.Suppliers" %>

<asp:Content ID="Head" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .mt-8{margin-top:8px}.mt-12{margin-top:12px}.mt-16{margin-top:16px}.mt-24{margin-top:24px}
        .val-msg{color:#d32f2f;font-size:.9rem}
        .table-wrap{overflow-x:auto}
        .search-row{display:flex;gap:12px;align-items:center}
        /* keep Materialize prefix icons aligned and labels non-overlapping */
        .input-field i.prefix { top:.75rem; }
        .input-field input[type=text], .input-field input[type=email], .input-field textarea.materialize-textarea { margin-left:3rem; }
        .input-field label { left:3rem; }
        .switch label .lever{margin:0 10px}
        .textarea-wrap textarea { min-height: 90px; }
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
                    <span class="card-title">Supplier</span>

                    <asp:HiddenField ID="hfId" runat="server" />

                    <div class="row">
                        <!-- Code -->
                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">qr_code_2</i>
                            <asp:TextBox ID="txtCode" runat="server" CssClass="validate" MaxLength="50" />
                            <label for="txtCode">Code</label>
                            <asp:RequiredFieldValidator ID="rfvCode" runat="server"
                                ControlToValidate="txtCode" CssClass="val-msg"
                                ErrorMessage="Code is required." />
                        </div>

                        <!-- Name -->
                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">factory</i>
                            <asp:TextBox ID="txtName" runat="server" CssClass="validate" MaxLength="200" />
                            <label for="txtName">Name</label>
                            <asp:RequiredFieldValidator ID="rfvName" runat="server"
                                ControlToValidate="txtName" CssClass="val-msg"
                                ErrorMessage="Name is required." />
                        </div>

                        <!-- Email -->
                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">email</i>
                            <asp:TextBox ID="txtEmail" runat="server" CssClass="validate" MaxLength="120" TextMode="Email" />
                            <label for="txtEmail">Email</label>
                            <asp:RegularExpressionValidator ID="revEmail" runat="server"
                                ControlToValidate="txtEmail" CssClass="val-msg"
                                ValidationExpression="^[^@\s]+@[^@\s]+\.[^@\s]+$"
                                ErrorMessage="Enter a valid email or leave blank." />
                        </div>

                        <!-- Phone -->
                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">call</i>
                            <asp:TextBox ID="txtPhone" runat="server" CssClass="validate" MaxLength="50" />
                            <label for="txtPhone">Phone</label>
                        </div>

                        <!-- Address -->
                        <div class="input-field col s12 textarea-wrap">
                            <i class="material-icons prefix">home</i>
                            <asp:TextBox ID="txtAddress" runat="server" CssClass="materialize-textarea" TextMode="MultiLine" MaxLength="300" />
                            <label for="txtAddress">Address</label>
                        </div>

                        <!-- Active -->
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
                    <span class="card-title">Suppliers</span>

                    <div class="search-row">
                        <div class="input-field" style="flex:1">
                            <i class="material-icons prefix">search</i>
                            <asp:TextBox ID="txtSearch" runat="server" />
                            <label for="txtSearch">Search (code / name / email / phone)</label>
                        </div>
                        <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn"
                            OnClick="btnSearch_Click" CausesValidation="false" />
                    </div>

                    <div class="table-wrap mt-16">
                        <asp:GridView ID="gv" runat="server" CssClass="responsive-table highlight"
                            AutoGenerateColumns="False" AllowPaging="true" PageSize="10"
                            OnPageIndexChanging="gv_PageIndexChanging"
                            OnSelectedIndexChanged="gv_SelectedIndexChanged"
                            DataKeyNames="SupplierId">
                            <Columns>
                                <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                <asp:BoundField DataField="SupplierId" HeaderText="ID" ReadOnly="true" />
                                <asp:BoundField DataField="Code" HeaderText="Code" />
                                <asp:BoundField DataField="Name" HeaderText="Name" />
                                <asp:BoundField DataField="Email" HeaderText="Email" />
                                <asp:BoundField DataField="Phone" HeaderText="Phone" />
                                <asp:BoundField DataField="Address" HeaderText="Address" />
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
            function initM() {
                try { M.updateTextFields(); } catch (e) { }
            }
            if (typeof(Sys) !== 'undefined') {
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(initM);
            }
            document.addEventListener('DOMContentLoaded', initM);
        })();
    </script>
</asp:Content>
