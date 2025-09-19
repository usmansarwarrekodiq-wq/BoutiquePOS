<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="PaymentMethod.aspx.cs" Inherits="BoutiquePOS.Web.PaymentMethod" MasterPageFile="~/Site.Master" %>
<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        /* Fix Materialize icon overlap with labels/inputs inside UpdatePanel */
        .input-field .prefix ~ input, 
        .input-field .prefix ~ textarea, 
        .input-field .prefix ~ .select-wrapper { margin-left: 3rem; width: calc(100% - 3rem); }
        .input-field .prefix ~ label { margin-left: 3rem; }
        .validate + .helper-text { margin-left: 3rem; }
        .grid-search { margin-top: 10px; }
        .card .card-title i { vertical-align: middle; }
        .switch label { display: flex; align-items: center; gap: 8px; }
        .materialize-red-text { color: #e51c23 !important; }
        .responsive-table-wrapper { overflow-x: auto; }
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server"></asp:ScriptManagerProxy>

    <asp:UpdatePanel ID="upMain" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <!-- Quick help -->
            <div class="row">
                <div class="col s12 m7">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">help_outline</i>How to use</span>
                            <ol class="grey-text text-darken-1" style="padding-left:18px">
                                <li>Enter a unique <b>Code</b> and a descriptive <b>Name</b>.</li>
                                <li>Toggle <b>Is Cash</b> if this is a cash tender; keep <b>Is Active</b> on to enable at POS.</li>
                                <li>Click <b>Save</b> to insert or update the currently selected record.</li>
                                <li>Use the grid on the right to <b>select-to-edit</b>; use the search box to filter by Code/Name.</li>
                                <li>Deleting a payment method referenced by sales will fail due to FK usage; deactivate instead.</li>
                            </ol>
                            <small class="grey-text">Note: <b>Code</b> must be unique. Duplicate codes show a friendly message.</small>
                        </div>
                    </div>
                </div>
            </div>

            <asp:ValidationSummary ID="valSummary" runat="server" CssClass="materialize-red-text" DisplayMode="BulletList" />

            <div class="row">
                <!-- Form -->
                <div class="col s12 m5">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">payment</i>Payment Method</span>

                            <asp:HiddenField ID="hfId" runat="server" />

                            <div class="input-field">
                                <i class="material-icons prefix">confirmation_number</i>
                                <asp:TextBox ID="txtCode" runat="server" CssClass="validate" MaxLength="40"></asp:TextBox>
                                <label for="txtCode">Code *</label>
                                <asp:RequiredFieldValidator ID="rfvCode" runat="server" ControlToValidate="txtCode" ErrorMessage="Code is required." Display="Dynamic" CssClass="materialize-red-text" />
                            </div>

                            <div class="input-field">
                                <i class="material-icons prefix">label</i>
                                <asp:TextBox ID="txtName" runat="server" CssClass="validate" MaxLength="120"></asp:TextBox>
                                <label for="txtName">Name *</label>
                                <asp:RequiredFieldValidator ID="rfvName" runat="server" ControlToValidate="txtName" ErrorMessage="Name is required." Display="Dynamic" CssClass="materialize-red-text" />
                            </div>

                            <div class="row">
                                <div class="col s6">
                                    <div class="switch">
                                        <label>
                                            <span>Is Cash</span>
                                            <asp:CheckBox ID="chkIsCash" runat="server" />
                                        </label>
                                    </div>
                                </div>
                                <div class="col s6">
                                    <div class="switch">
                                        <label>
                                            <span>Is Active</span>
                                            <asp:CheckBox ID="chkIsActive" runat="server" Checked="true" />
                                        </label>
                                    </div>
                                </div>
                            </div>

                            <div class="row">
                                <div class="col s12 right-align">
                                    <asp:Button ID="btnNew" runat="server" Text="New" CssClass="btn-flat" OnClick="btnNew_Click" />
                                    <asp:Button ID="btnSave" runat="server" Text="Save" CssClass="btn" OnClick="btnSave_Click" />
                                    <asp:Button ID="btnDelete" runat="server" Text="Delete" CssClass="btn red" OnClick="btnDelete_Click" OnClientClick="return confirm('Delete this payment method?');" />
                                </div>
                            </div>
                        </div>
                    </div>
                </div>

                <!-- Grid -->
                <div class="col s12 m7">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">view_list</i>Payment Methods</span>

                            <div class="row grid-search">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="txtSearch" runat="server" CssClass="validate" MaxLength="120"></asp:TextBox>
                                    <label for="txtSearch">Search code or name...</label>
                                </div>
                                <div class="col s12 right-align" style="margin-bottom:10px">
                                    <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn-small" OnClick="btnSearch_Click" />
                                    <asp:Button ID="btnClear" runat="server" Text="Clear" CssClass="btn-small grey" OnClick="btnClear_Click" />
                                </div>
                            </div>

                            <div class="responsive-table-wrapper">
                                <asp:GridView ID="gv" runat="server" CssClass="highlight responsive-table" AutoGenerateColumns="False"
                                    AllowPaging="true" PageSize="10" OnPageIndexChanging="gv_PageIndexChanging"
                                    OnSelectedIndexChanged="gv_SelectedIndexChanged" DataKeyNames="PaymentMethodId">
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="True" SelectText="Edit" />
                                        <asp:BoundField DataField="PaymentMethodId" HeaderText="ID" ReadOnly="true" />
                                        <asp:BoundField DataField="Code" HeaderText="Code" />
                                        <asp:BoundField DataField="Name" HeaderText="Name" />
                                        <asp:CheckBoxField DataField="IsCash" HeaderText="Cash" />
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
        </Triggers>
    </asp:UpdatePanel>

    <script type="text/javascript">
        // Materialize helpers
        function Toast(msg) { M.toast({ html: msg }); }
        // Re-init Materialize labels/inputs after async postback
        if (Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
            var prm = Sys.WebForms.PageRequestManager.getInstance();
            prm.add_endRequest(function () {
                setTimeout(function () { M.updateTextFields(); }, 50);
            });
        }
        document.addEventListener('DOMContentLoaded', function () {
            M.updateTextFields();
        });
    </script>
</asp:Content>
