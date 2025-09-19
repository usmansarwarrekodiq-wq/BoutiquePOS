<%@ Page Title="Audit Log" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="AuditLog.aspx.cs" Inherits="BoutiquePOS.AuditLogPage" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .input-field i.prefix { top:.75rem; } /* fix icon/label overlap */
        .val-msg { margin-left:3rem; }
        .responsive-table-wrapper { overflow-x:auto; }
        .filters .col { margin-bottom: 0.5rem; }
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />
    <asp:UpdatePanel ID="UP" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <div class="row">
                <div class="col s12">
                    <h5><i class="material-icons left">history</i>Audit Log</h5>
                    <span class="grey-text text-darken-1">Read-only, filterable view of audit trails.</span>
                </div>
            </div>

            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text val-msg" />

            <!-- Filters -->
            <div class="row card filters">
                <div class="card-content">
                    <div class="row">
                        <div class="input-field col s12 m4">
                            <i class="material-icons prefix">search</i>
                            <asp:TextBox ID="TxtSearch" runat="server" />
                            <label for="TxtSearch">Search Action / Entity / Details</label>
                        </div>

                        <div class="input-field col s12 m2">
                            <i class="material-icons prefix">store</i>
                            <asp:DropDownList ID="DdlShop" runat="server" CssClass="browser-default"></asp:DropDownList>
                            <label class="active">Shop (optional)</label>
                        </div>

                        <div class="input-field col s12 m2">
                            <i class="material-icons prefix">person</i>
                            <asp:DropDownList ID="DdlUser" runat="server" CssClass="browser-default"></asp:DropDownList>
                            <label class="active">User (optional)</label>
                        </div>

                        <div class="input-field col s6 m2">
                            <i class="material-icons prefix">event</i>
                            <asp:TextBox ID="TxtFrom" runat="server" placeholder="YYYY-MM-DD" />
                            <label for="TxtFrom">From (UTC)</label>
                        </div>

                        <div class="input-field col s6 m2">
                            <i class="material-icons prefix">event</i>
                            <asp:TextBox ID="TxtTo" runat="server" placeholder="YYYY-MM-DD" />
                            <label for="TxtTo">To (UTC)</label>
                        </div>

                        <div class="col s12" style="margin-top:6px">
                            <asp:Button ID="BtnApply" runat="server" CssClass="btn" Text="Apply Filters" OnClick="BtnApply_Click" />
                            <asp:Button ID="BtnClear" runat="server" CssClass="btn grey lighten-1" Text="Clear" OnClick="BtnClear_Click" />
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
                                    DataKeyNames="AuditId">
                                    <Columns>
                                        <asp:ButtonField CommandName="select" Text="view" HeaderText="View" />
                                        <asp:BoundField DataField="AuditId" HeaderText="ID" />
                                        <asp:BoundField DataField="CreatedAtUtc" HeaderText="Created (UTC)" />
                                        <asp:BoundField DataField="ShopLabel" HeaderText="Shop" />
                                        <asp:BoundField DataField="UserLabel" HeaderText="User" />
                                        <asp:BoundField DataField="Action" HeaderText="Action" />
                                        <asp:BoundField DataField="Entity" HeaderText="Entity" />
                                        <asp:BoundField DataField="EntityId" HeaderText="EntityId" />
                                        <asp:BoundField DataField="DetailsShort" HeaderText="Details" />
                                    </Columns>
                                </asp:GridView>
                            </div>

                            <!-- Details viewer -->
                            <asp:Panel ID="PnlDetails" runat="server" Visible="false" Style="margin-top:12px">
                                <div class="card grey lighten-4">
                                    <div class="card-content">
                                        <span class="card-title"><i class="material-icons left">article</i>Entry Details</span>
                                        <pre style="white-space:pre-wrap;word-wrap:break-word;" id="preDetails" runat="server"></pre>
                                    </div>
                                </div>
                            </asp:Panel>

                        </div>
                    </div>
                </div>
            </div>

        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
