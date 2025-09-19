<%@ Page Title="Cash Transactions" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="CashTxn.aspx.cs" Inherits="BoutiquePOS.CashTxnPage" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .input-field i.prefix { top: .75rem; }
        .val-msg { margin-left: 3rem; }
        .responsive-table-wrapper { overflow-x:auto; }
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />

    <asp:UpdatePanel ID="UP" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <div class="row">
                <div class="col s12">
                    <h5><i class="material-icons left">payments</i>Cash Transactions</h5>
                    <span class="grey-text text-darken-1">Record cash in/out linked to a shift.</span>
                </div>
            </div>

            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text val-msg" />

            <div class="row">
                <!-- Form -->
                <div class="col s12 m5">
                    <div class="card">
                        <div class="card-content">
                            <div class="row">

                                <!-- Shift (open shifts first) -->
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">schedule</i>
                                    <asp:DropDownList ID="DdlShift" runat="server" CssClass="browser-default"></asp:DropDownList>
                                    <label class="active">Shift</label>
                                    <asp:RequiredFieldValidator ID="ReqShift" runat="server" ControlToValidate="DdlShift" InitialValue="" ErrorMessage="Shift is required." CssClass="red-text val-msg" />
                                </div>

                                <!-- TxnType -->
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">label</i>
                                    <asp:TextBox ID="TxtTxnType" runat="server" MaxLength="30"></asp:TextBox>
                                    <label for="TxtTxnType">Txn Type (e.g., CASH_IN, CASH_OUT)</label>
                                    <asp:RequiredFieldValidator ID="ReqType" runat="server" ControlToValidate="TxtTxnType" ErrorMessage="Txn Type is required." CssClass="red-text val-msg" />
                                </div>

                                <!-- Amount -->
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">attach_money</i>
                                    <asp:TextBox ID="TxtAmount" runat="server" TextMode="Number"></asp:TextBox>
                                    <label for="TxtAmount">Amount</label>
                                    <asp:RequiredFieldValidator ID="ReqAmount" runat="server" ControlToValidate="TxtAmount" ErrorMessage="Amount is required." CssClass="red-text val-msg" />
                                </div>

                                <!-- Optional -->
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">notes</i>
                                    <asp:TextBox ID="TxtNotes" runat="server" MaxLength="200"></asp:TextBox>
                                    <label for="TxtNotes">Notes (optional)</label>
                                </div>

                                <div class="input-field col s12">
                                    <i class="material-icons prefix">link</i>
                                    <asp:TextBox ID="TxtRefTable" runat="server" MaxLength="50"></asp:TextBox>
                                    <label for="TxtRefTable">Ref Table (optional)</label>
                                </div>

                                <div class="input-field col s12">
                                    <i class="material-icons prefix">tag</i>
                                    <asp:TextBox ID="TxtRefId" runat="server" TextMode="Number"></asp:TextBox>
                                    <label for="TxtRefId">Ref Id (optional)</label>
                                </div>

                                <asp:HiddenField ID="HfCashTxnId" runat="server" />

                                <div class="col s12" style="margin-top:8px">
                                    <asp:Button ID="BtnSave" runat="server" CssClass="btn" Text="Save" OnClick="BtnSave_Click" />
                                    <asp:Button ID="BtnNew" runat="server" CssClass="btn grey lighten-1" Text="New" OnClick="BtnNew_Click" />
                                    <asp:Button ID="BtnDelete" runat="server" CssClass="btn red lighten-1" Text="Delete" OnClick="BtnDelete_Click" OnClientClick="return confirm('Delete this transaction?');" />
                                </div>

                                <div class="col s12" style="margin-top:8px">
                                    <small class="grey-text">Required columns: ShiftId, TxnType, Amount. CreatedAtUtc is set by default.</small>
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
                                    <label for="TxtSearch">Search by type/notes/ref...</label>
                                </div>
                            </div>

                            <div class="responsive-table-wrapper">
                                <asp:GridView ID="GV" runat="server" CssClass="striped responsive-table"
                                    AutoGenerateColumns="false" AllowPaging="true" PageSize="10"
                                    OnPageIndexChanging="GV_PageIndexChanging" OnRowCommand="GV_RowCommand" DataKeyNames="CashTxnId">
                                    <Columns>
                                        <asp:ButtonField CommandName="select" Text="select" HeaderText="Select" />
                                        <asp:BoundField DataField="CashTxnId" HeaderText="ID" />
                                        <asp:BoundField DataField="ShiftId" HeaderText="Shift" />
                                        <asp:BoundField DataField="RegisterCode" HeaderText="Register" />
                                        <asp:BoundField DataField="TxnType" HeaderText="Type" />
                                        <asp:BoundField DataField="Amount" HeaderText="Amount" />
                                        <asp:BoundField DataField="Notes" HeaderText="Notes" />
                                        <asp:BoundField DataField="RefTable" HeaderText="RefTable" />
                                        <asp:BoundField DataField="RefId" HeaderText="RefId" />
                                        <asp:BoundField DataField="CreatedAtUtc" HeaderText="Created (UTC)" />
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
