<%@ Page Title="User Sessions" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="UserSessions.aspx.cs" Inherits="BoutiquePOS.UserSessionsPage" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .input-field i.prefix { top:.75rem; }
        .val-msg { margin-left:3rem; }
        .responsive-table-wrapper { overflow-x:auto; }
        .chip-yes { background:#e8f5e9; }
        .chip-no { background:#ffebee; }
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />
    <asp:UpdatePanel ID="UP" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <div class="row">
                <div class="col s12">
                    <h5><i class="material-icons left">verified_user</i>User Sessions</h5>
                    <span class="grey-text text-darken-1">Read-only with revoke option.</span>
                </div>
            </div>

            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text val-msg" />

            <!-- Filters -->
            <div class="row card">
                <div class="card-content">
                    <div class="row">
                        <div class="input-field col s12 m5">
                            <i class="material-icons prefix">search</i>
                            <asp:TextBox ID="TxtSearch" runat="server" />
                            <label for="TxtSearch">Search by Username / Shop / Device</label>
                        </div>
                        <div class="input-field col s6 m2">
                            <i class="material-icons prefix">event</i>
                            <asp:TextBox ID="TxtFrom" runat="server" placeholder="YYYY-MM-DD" />
                            <label for="TxtFrom">Issued From (UTC)</label>
                        </div>
                        <div class="input-field col s6 m2">
                            <i class="material-icons prefix">event</i>
                            <asp:TextBox ID="TxtTo" runat="server" placeholder="YYYY-MM-DD" />
                            <label for="TxtTo">To (UTC)</label>
                        </div>
                        <div class="input-field col s12 m3">
                            <label style="top:-16px;position:relative" class="active">Active only</label>
                            <div class="switch">
                                <label>
                                    <span class="grey-text">No</span>
                                    <asp:CheckBox ID="ChkActiveOnly" runat="server" Checked="true" />
                                    <span class="lever"></span>
                                    <span class="grey-text">Yes</span>
                                </label>
                            </div>
                        </div>
                        <div class="col s12" style="margin-top:6px">
                            <asp:Button ID="BtnApply" runat="server" CssClass="btn" Text="Apply Filters" OnClick="BtnApply_Click" />
                            <asp:Button ID="BtnClear" runat="server" CssClass="btn grey lighten-1" Text="Clear" OnClick="BtnClear_Click" />
                            <asp:Button ID="BtnRevoke" runat="server" CssClass="btn red lighten-1" Text="Revoke Selected" OnClick="BtnRevoke_Click"
                                OnClientClick="return confirm('Revoke selected session?');" />
                        </div>
                    </div>
                </div>
            </div>

            <!-- Grid -->
            <div class="row">
                <div class="col s12">
                    <div class="card">
                        <div class="card-content">
                            <div class="responsive-table-wrapper">
                                <asp:GridView ID="GV" runat="server" CssClass="striped responsive-table"
                                    AutoGenerateColumns="false" AllowPaging="true" PageSize="20"
                                    OnPageIndexChanging="GV_PageIndexChanging"
                                    OnRowCommand="GV_RowCommand"
                                    DataKeyNames="SessionId">
                                    <Columns>
                                        <asp:ButtonField CommandName="select" Text="select" HeaderText="Select" />
                                        <asp:BoundField DataField="SessionId" HeaderText="SessionId" />
                                        <asp:BoundField DataField="IssuedAtUtc" HeaderText="Issued (UTC)" />
                                        <asp:BoundField DataField="ExpiresAtUtc" HeaderText="Expires (UTC)" />
                                        <asp:BoundField DataField="LastSeenUtc" HeaderText="Last Seen (UTC)" />
                                        <asp:BoundField DataField="UserLabel" HeaderText="User" />
                                        <asp:BoundField DataField="ShopLabel" HeaderText="Shop" />
                                        <asp:BoundField DataField="DeviceLabel" HeaderText="Device" />
                                        <asp:BoundField DataField="IsRevoked" HeaderText="Revoked" />
                                    </Columns>
                                </asp:GridView>
                            </div>

                            <asp:HiddenField ID="HfSessionId" runat="server" />
                            <div class="grey-text" style="margin-top:6px">
                                Tip: Select a row, then click <b>Revoke Selected</b> to immediately invalidate it.
                            </div>
                        </div>
                    </div>
                </div>
            </div>

        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
