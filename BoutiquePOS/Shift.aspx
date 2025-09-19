<%@ Page Title="Shifts" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="Shift.aspx.cs" Inherits="BoutiquePOS.ShiftPage" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .input-field i.prefix { top: .75rem; } /* avoid icon/label overlap */
        .val-msg { margin-left: 3rem; }
        .responsive-table-wrapper { overflow-x:auto; }
        .switch label input[type=checkbox]:checked + .lever::after { left: 1.5rem; }
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />

    <asp:UpdatePanel ID="UP" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <div class="row">
                <div class="col s12">
                    <h5><i class="material-icons left">schedule</i>Shifts</h5>
                    <span class="grey-text text-darken-1">Open and close cash register shifts.</span>
                </div>
            </div>

            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text val-msg" />

            <div class="row">
                <!-- Form -->
                <div class="col s12 m5">
                    <div class="card">
                        <div class="card-content">
                            <div class="row">

                                <!-- Shop -->
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">store</i>
                                    <asp:DropDownList ID="DdlShop" runat="server" CssClass="browser-default" AutoPostBack="true" OnSelectedIndexChanged="DdlShop_SelectedIndexChanged"></asp:DropDownList>
                                    <label class="active">Shop</label>
                                    <asp:RequiredFieldValidator ID="ReqShop" runat="server" ControlToValidate="DdlShop" InitialValue="" ErrorMessage="Shop is required." CssClass="red-text val-msg" />
                                </div>

                                <!-- Register (filtered by shop) -->
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">point_of_sale</i>
                                    <asp:DropDownList ID="DdlRegister" runat="server" CssClass="browser-default"></asp:DropDownList>
                                    <label class="active">Register</label>
                                    <asp:RequiredFieldValidator ID="ReqReg" runat="server" ControlToValidate="DdlRegister" InitialValue="" ErrorMessage="Register is required." CssClass="red-text val-msg" />
                                </div>

                                <!-- OpenedBy (User) -->
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">person</i>
                                    <asp:DropDownList ID="DdlOpenedBy" runat="server" CssClass="browser-default"></asp:DropDownList>
                                    <label class="active">Opened By</label>
                                    <asp:RequiredFieldValidator ID="ReqOpenedBy" runat="server" ControlToValidate="DdlOpenedBy" InitialValue="" ErrorMessage="Opened By is required." CssClass="red-text val-msg" />
                                </div>

                                <!-- Opening Float -->
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">attach_money</i>
                                    <asp:TextBox ID="TxtOpeningFloat" runat="server" TextMode="Number"></asp:TextBox>
                                    <label for="TxtOpeningFloat">Opening Float</label>
                                    <asp:RequiredFieldValidator ID="ReqOpeningFloat" runat="server" ControlToValidate="TxtOpeningFloat" ErrorMessage="Opening Float is required." CssClass="red-text val-msg" />
                                </div>

                                <!-- Status -->
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">flag</i>
                                    <asp:DropDownList ID="DdlStatus" runat="server" CssClass="browser-default">
                                        <asp:ListItem Text="OPEN" Value="OPEN"></asp:ListItem>
                                        <asp:ListItem Text="CLOSED" Value="CLOSED"></asp:ListItem>
                                    </asp:DropDownList>
                                    <label class="active">Status</label>
                                    <asp:RequiredFieldValidator ID="ReqStatus" runat="server" ControlToValidate="DdlStatus" ErrorMessage="Status is required." CssClass="red-text val-msg" />
                                </div>

                                <!-- Optional closing cash (for edits) -->
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">money_off</i>
                                    <asp:TextBox ID="TxtClosingCash" runat="server" TextMode="Number"></asp:TextBox>
                                    <label for="TxtClosingCash">Closing Cash (optional)</label>
                                </div>

                                <asp:HiddenField ID="HfShiftId" runat="server" />

                                <div class="col s12" style="margin-top:8px">
                                    <asp:Button ID="BtnSave" runat="server" CssClass="btn" Text="Save" OnClick="BtnSave_Click" />
                                    <asp:Button ID="BtnNew" runat="server" CssClass="btn grey lighten-1" Text="New" OnClick="BtnNew_Click" />
                                    <asp:Button ID="BtnDelete" runat="server" CssClass="btn red lighten-1" Text="Delete" OnClick="BtnDelete_Click" OnClientClick="return confirm('Delete this shift?');" />
                                    <asp:Button ID="BtnClose" runat="server" CssClass="btn orange" Text="Close Shift" OnClick="BtnClose_Click" />
                                </div>

                                <div class="col s12" style="margin-top:8px">
                                    <small class="grey-text">Required columns: ShopId, RegisterId, OpenedBy, OpenedAtUtc, OpeningFloat, Status. ClosedBy/ClosedAtUtc/ClosingCash are set when closing the shift.</small>
                                </div>

                            </div>
                        </div>
                    </div>
                </div>

                <!-- Grid -->
                <div class="col s12 m7">
                    <div class="card">
                        <div class="card-content">
                            <div class="row" style="margin-bottom:0;">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="TxtSearch" runat="server" AutoPostBack="true" OnTextChanged="BtnSearch_Click" />
                                    <label for="TxtSearch">Search by shop/register/status...</label>
                                </div>
                            </div>

                            <div class="responsive-table-wrapper">
                                <asp:GridView ID="GV" runat="server" CssClass="striped responsive-table"
                                    AutoGenerateColumns="false" AllowPaging="true" PageSize="10"
                                    OnPageIndexChanging="GV_PageIndexChanging" OnRowCommand="GV_RowCommand" DataKeyNames="ShiftId">
                                    <Columns>
                                        <asp:ButtonField CommandName="select" Text="select" HeaderText="Select" />
                                        <asp:BoundField DataField="ShiftId" HeaderText="ID" />
                                        <asp:BoundField DataField="ShopCode" HeaderText="Shop" />
                                        <asp:BoundField DataField="RegisterCode" HeaderText="Register" />
                                        <asp:BoundField DataField="OpenedByUser" HeaderText="Opened By" />
                                        <asp:BoundField DataField="OpenedAtUtc" HeaderText="Opened (UTC)" />
                                        <asp:BoundField DataField="ClosedAtUtc" HeaderText="Closed (UTC)" />
                                        <asp:BoundField DataField="OpeningFloat" HeaderText="Opening Float" />
                                        <asp:BoundField DataField="ClosingCash" HeaderText="Closing Cash" />
                                        <asp:BoundField DataField="Status" HeaderText="Status" />
                                    </Columns>
                                </asp:GridView>
                            </div>

                        </div>
                    </div>
                </div>
            </div>

        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
