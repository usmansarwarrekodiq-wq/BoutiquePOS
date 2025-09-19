<%@ Page Title="Permissions" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="Permission.aspx.cs" Inherits="BoutiquePOS.PermissionPage" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        /* Prevent Materialize prefix icon overlap inside UpdatePanel */
        .input-field i.prefix { top: .75rem; }
        .val-msg { margin-left: 3rem; }
        .responsive-table-wrapper { overflow-x:auto; }
        .preset-row .browser-default, .group-row .browser-default, .key-row .browser-default { margin-top: 18px; }
        .preset-row .btn, .group-row .btn, .key-row .btn { margin-top: 22px; }
        /* Small tweak for switches in updatepanels (global fix you've asked for) */
        .switch label input[type=checkbox]:checked + .lever::after { left: 1.5rem; }
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />

    <asp:UpdatePanel ID="UP" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <div class="row">
                <div class="col s12">
                    <h5><i class="material-icons left">vpn_key</i>Permissions</h5>
                    <span class="grey-text text-darken-1">Pick existing or create new Group/Key; presets included for speed.</span>
                </div>
            </div>

            <!-- Quick help -->
            <div class="row">
                <div class="col s12 m7">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">help_outline</i>How to use</span>
                            <ol class="grey-text text-darken-1" style="padding-left:18px">
                                <li>(Optional) Choose a <b>Preset</b> and click <b>Apply</b> to auto-fill.</li>
                                <li>For <b>Group</b>: either select an existing Group or type a <b>New Group</b>.</li>
                                <li>For <b>Key</b>: either select an existing Key (suggested list can be filtered by Group) or type a <b>New Key</b>.</li>
                                <li>Edit <b>Description</b> (optional), then click <b>Save</b>.</li>
                                <li>Use the grid on the right to <b>select-to-edit</b> existing permissions; use search to filter.</li>
                            </ol>
                            <small class="grey-text">Note: Key must be unique. Deleting a permission that’s assigned to a role will fail due to FK constraints.</small>
                        </div>
                    </div>
                </div>
            </div>

            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text val-msg" />

            <!-- Preset picker -->
            <div class="row preset-row">
                <div class="input-field col s9">
                    <i class="material-icons prefix">list</i>
                    <asp:DropDownList ID="DdlPreset" runat="server" CssClass="browser-default"></asp:DropDownList>
                    <label class="active">Preset (optional)</label>
                </div>
                <div class="input-field col s3">
                    <asp:Button ID="BtnApplyPreset" runat="server" CssClass="btn" Text="Apply" OnClick="BtnApplyPreset_Click" />
                </div>
            </div>

            <div class="row">
                <!-- Group pick-or-create -->
                <div class="col s12 m6">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">folder</i>Group</span>
                            <div class="row group-row">
                                <div class="input-field col s7">
                                    <asp:DropDownList ID="DdlGroup" runat="server" CssClass="browser-default" AutoPostBack="true" OnSelectedIndexChanged="DdlGroup_SelectedIndexChanged"></asp:DropDownList>
                                    <label class="active">Select existing Group</label>
                                </div>
                                <div class="input-field col s5">
                                    <i class="material-icons prefix">create_new_folder</i>
                                    <asp:TextBox ID="TxtNewGroup" runat="server" MaxLength="60"></asp:TextBox>
                                    <label for="TxtNewGroup">Or type new Group</label>
                                </div>
                            </div>
                        </div>
                    </div>
                </div>

                <!-- Key pick-or-create -->
                <div class="col s12 m6">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">label_important</i>Key</span>
                            <div class="row key-row">
                                <div class="input-field col s7">
                                    <asp:DropDownList ID="DdlExistingKey" runat="server" CssClass="browser-default" AutoPostBack="true" OnSelectedIndexChanged="DdlExistingKey_SelectedIndexChanged"></asp:DropDownList>
                                    <label class="active">Select existing Key (filtered by Group)</label>
                                </div>
                                <div class="input-field col s5">
                                    <i class="material-icons prefix">add</i>
                                    <asp:TextBox ID="TxtKey" runat="server" MaxLength="120"></asp:TextBox>
                                    <label for="TxtKey">Or type new Key (unique)</label>
                                    <asp:RequiredFieldValidator ID="ReqKey" runat="server" ControlToValidate="TxtKey"
                                        ErrorMessage="Key is required." CssClass="red-text val-msg" />
                                </div>
                            </div>
                        </div>
                    </div>
                </div>
            </div>

            <!-- Description + actions -->
            <div class="row">
                <div class="col s12 m6">
                    <div class="card">
                        <div class="card-content">
                            <div class="row">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">notes</i>
                                    <asp:TextBox ID="TxtDescription" runat="server" TextMode="MultiLine" Rows="3" MaxLength="300"></asp:TextBox>
                                    <label for="TxtDescription">Description (optional)</label>
                                </div>

                                <asp:HiddenField ID="HfPermissionId" runat="server" />

                                <div class="col s12" style="margin-top:8px">
                                    <asp:Button ID="BtnSave" runat="server" CssClass="btn" Text="Save" OnClick="BtnSave_Click" />
                                    <asp:Button ID="BtnNew" runat="server" CssClass="btn grey lighten-1" Text="New" OnClick="BtnNew_Click" />
                                    <asp:Button ID="BtnDelete" runat="server" CssClass="btn red lighten-1" Text="Delete" OnClick="BtnDelete_Click"
                                        OnClientClick="return confirm('Delete this permission?');" />
                                </div>

                                <div class="col s12" style="margin-top:8px">
                                    <small class="grey-text">Tip: New Group (if provided) overrides the selected Group.</small>
                                </div>
                            </div>
                        </div>
                    </div>
                </div>

                <!-- Grid -->
                <div class="col s12 m6">
                    <div class="card">
                        <div class="card-content">
                            <div class="row" style="margin-bottom:0;">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="TxtSearch" runat="server" AutoPostBack="true" OnTextChanged="BtnSearch_Click" />
                                    <label for="TxtSearch">Search by key/group/description...</label>
                                </div>
                            </div>

                            <div class="responsive-table-wrapper">
                                <asp:GridView ID="GV" runat="server" CssClass="striped responsive-table"
                                    AutoGenerateColumns="false" AllowPaging="true" PageSize="10"
                                    OnPageIndexChanging="GV_PageIndexChanging"
                                    OnRowCommand="GV_RowCommand" DataKeyNames="PermissionId">
                                    <Columns>
                                        <asp:ButtonField CommandName="select" Text="select" HeaderText="Select" />
                                        <asp:BoundField DataField="PermissionId" HeaderText="ID" ReadOnly="true" />
                                        <asp:BoundField DataField="Key" HeaderText="Key" />
                                        <asp:BoundField DataField="Group" HeaderText="Group" />
                                        <asp:BoundField DataField="Description" HeaderText="Description" />
                                    </Columns>
                                </asp:GridView>
                            </div>

                        </div>
                    </div>
                </div>
            </div>

        </ContentTemplate>
        <Triggers></Triggers>
    </asp:UpdatePanel>
</asp:Content>
