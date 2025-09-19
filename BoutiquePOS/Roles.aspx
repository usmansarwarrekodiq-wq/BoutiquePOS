<%@ Page Title="Roles" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="Roles.aspx.cs" Inherits="BoutiquePOS.Roles" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .form-row{margin-bottom:12px}
        .sticky-actions{position:sticky; bottom:0; background:#fff; padding:8px 0}
        /* Ensure Materialize checkboxes show inside GridView rows */
        #<%= GVAllPerms.ClientID %> input[type=checkbox]{position:static; opacity:1; pointer-events:auto;}
        #<%= GVAllPerms.ClientID %> label{display:inline-flex; align-items:center; gap:6px; margin:0;}
        /* Make header checkbox align nicely */
        .perm-header{display:inline-flex; align-items:center; gap:6px;}
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="SMP" runat="server" />

    <asp:UpdatePanel ID="UP1" runat="server" UpdateMode="Conditional" ChildrenAsTriggers="true">
        <ContentTemplate>
            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text text-darken-2" />

            <div class="row">
                <!-- Role form -->
                <div class="col s12 m5">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">admin_panel_settings</i> Role</span>
                            <asp:HiddenField ID="HFId" runat="server" />

                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtCode" runat="server" MaxLength="50" CssClass="validate"></asp:TextBox>
                                <label for="TxtCode">Code *</label>
                                <asp:RequiredFieldValidator ID="RFVCode" runat="server" ControlToValidate="TxtCode"
                                    ErrorMessage="Code required." Display="Dynamic" />
                            </div>

                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtName" runat="server" MaxLength="100" CssClass="validate"></asp:TextBox>
                                <label for="TxtName">Name *</label>
                                <asp:RequiredFieldValidator ID="RFVName" runat="server" ControlToValidate="TxtName"
                                    ErrorMessage="Name required." Display="Dynamic" />
                            </div>

                            <div class="switch form-row">
                                <label>System Role
                                    <asp:CheckBox ID="ChkSystem" runat="server" />
                                    <span class="lever"></span>
                                </label>
                            </div>

                            <div class="form-row">
                                <asp:Button ID="BtnSave" runat="server" Text="Save Role" CssClass="btn" OnClick="BtnSave_Click" />
                                <asp:Button ID="BtnNew" runat="server" Text="New" CssClass="btn-flat" OnClick="BtnNew_Click" />
                                <asp:Button ID="BtnDelete" runat="server" Text="Delete" CssClass="btn red lighten-1" OnClick="BtnDelete_Click" />
                            </div>
                        </div>
                    </div>
                </div>

                <!-- Roles list + all permissions -->
                <div class="col s12 m7">
                    <!-- Roles grid -->
                    <div class="card">
                        <div class="card-content">
                            <div class="row" style="margin-bottom:0;">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="TxtSearch" runat="server"></asp:TextBox>
                                    <label for="TxtSearch">Search roles by code or name</label>
                                </div>
                                <div class="col s12">
                                    <asp:Button ID="BtnSearch" runat="server" Text="Search" CssClass="btn" OnClick="BtnSearch_Click" />
                                </div>
                            </div>

                            <div class="responsive-table">
                                <asp:GridView ID="GV" runat="server" CssClass="highlight striped"
                                    AutoGenerateColumns="False" DataKeyNames="RoleId"
                                    AllowPaging="true" PageSize="10"
                                    OnPageIndexChanging="GV_PageIndexChanging"
                                    OnSelectedIndexChanged="GV_SelectedIndexChanged"
                                    OnRowCommand="GV_RowCommand">
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="true" SelectText="Edit" CausesValidation="false" />
                                        <asp:BoundField DataField="RoleId" HeaderText="ID" />
                                        <asp:BoundField DataField="Code" HeaderText="Code" />
                                        <asp:BoundField DataField="Name" HeaderText="Name" />
                                        <asp:CheckBoxField DataField="IsSystem" HeaderText="System" />
                                    </Columns>
                                </asp:GridView>
                            </div>
                        </div>
                    </div>

                    <!-- ALL permissions with checkboxes -->
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">lock</i> Assign Permissions</span>

                            <div class="row" style="margin-bottom:8px;">
                                <div class="col s12 m6">
                                    <label class="perm-header">
                                        <input type="checkbox" id="chkAll" onclick="toggleAllPerms(this)" />
                                        <span>Select / Unselect All</span>
                                    </label>
                                </div>
                                <div class="input-field col s12 m6">
                                    <i class="material-icons prefix">search</i>
                                    <input id="permFilter" type="text" onkeyup="filterPerms()" />
                                    <label for="permFilter">Filter permissions…</label>
                                </div>
                            </div>

                            <div class="responsive-table">
                                <asp:GridView ID="GVAllPerms" runat="server" CssClass="highlight striped"
                                    AutoGenerateColumns="False" AllowPaging="true" PageSize="15"
                                    OnPageIndexChanging="GVAllPerms_PageIndexChanging"
                                    OnRowDataBound="GVAllPerms_RowDataBound">
                                    <Columns>
                                        <asp:TemplateField HeaderText="✓">
                                            <ItemTemplate>
                                                <label>
                                                    <asp:CheckBox ID="ChkAssign" runat="server" CssClass="filled-in" />
                                                    <span></span>
                                                </label>
                                                <asp:HiddenField ID="HFPermissionId" runat="server" Value='<%# Eval("PermissionId") %>' />
                                                <asp:HiddenField ID="HFAssigned" runat="server" Value='<%# Eval("IsAssigned") %>' />
                                            </ItemTemplate>
                                            <ItemStyle Width="60px" />
                                        </asp:TemplateField>
                                        <asp:BoundField DataField="PermissionId" HeaderText="ID" />
                                        <asp:BoundField DataField="Key" HeaderText="Key" />
                                        <asp:BoundField DataField="Group" HeaderText="Group" />
                                        <asp:BoundField DataField="Description" HeaderText="Description" />
                                    </Columns>
                                </asp:GridView>
                            </div>

                            <div class="right-align sticky-actions">
                                <asp:Button ID="BtnSavePerms" runat="server" Text="Save Permissions" CssClass="btn" OnClick="BtnSavePerms_Click" />
                            </div>
                        </div>
                    </div>
                </div>
            </div>

            <!-- Materialize helpers for partial postbacks -->
            <script type="text/javascript">
                function Toast(msg) { M.toast({ html: msg }); }
                function toggleAllPerms(master) {
                    var gv = document.getElementById('<%= GVAllPerms.ClientID %>');
                    if (!gv) return;
                    var boxes = gv.querySelectorAll('input[type=checkbox][id$=ChkAssign]');
                    for (var i = 0; i < boxes.length; i++) { boxes[i].checked = master.checked; }
                }
                function filterPerms() {
                    var q = (document.getElementById('permFilter').value || '').toLowerCase();
                    var gv = document.getElementById('<%= GVAllPerms.ClientID %>');
                    if (!gv) return;
                    var rows = gv.getElementsByTagName('tr');
                    for (var i = 1; i < rows.length; i++) {
                        var t = rows[i].innerText.toLowerCase();
                        rows[i].style.display = t.indexOf(q) >= 0 ? '' : 'none';
                    }
                }
                // keep labels floated after async updates
                function mzHook() { try { M.updateTextFields(); } catch (e) { } }
                if (Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
                    Sys.WebForms.PageRequestManager.getInstance().add_endRequest(mzHook);
                }
                document.addEventListener('DOMContentLoaded', mzHook);
            </script>
        </ContentTemplate>

 
        <Triggers>
            <asp:AsyncPostBackTrigger ControlID="GV" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="BtnSavePerms" EventName="Click" />
        </Triggers>
    </asp:UpdatePanel>
</asp:Content>
