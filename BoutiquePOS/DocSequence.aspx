<%@ Page Title="Document Sequences" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="DocSequence.aspx.cs" Inherits="BoutiquePOS.DocSequencePage" %>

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
                    <h5><i class="material-icons left">confirmation_number</i>Document Sequences</h5>
                    <span class="grey-text text-darken-1">Per-shop doc number prefix & last number.</span>
                </div>
            </div>
            <!-- Quick help -->
<div class="row">
    <div class="col s12 m7">
        <div class="card">
            <div class="card-content">
                <span class="card-title"><i class="material-icons left">help_outline</i>How to use</span>
                <ol class="grey-text text-darken-1" style="padding-left:18px">
                    <li>Select a <b>Shop</b> (autocomplete drop-down lists active shops).</li>
                    <li>Enter a document <b>Prefix</b> (e.g., <code>S</code>, <code>PK</code>).</li>
                    <li>Set the current <b>Last Number</b> (system will increment from this value).</li>
                    <li>Click <b>Save</b> to upsert (one sequence per shop). Use <b>New</b> to clear; <b>Delete</b> to remove the shop’s sequence.</li>
                    <li>Use the grid on the right to <b>select-to-edit</b> existing sequences; the search box filters by shop code/name.</li>
                </ol>
                <small class="grey-text">Note: Primary key is <b>ShopId</b>. Each shop can have only one sequence.</small>
            </div>
        </div>
    </div>
</div>

            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text val-msg" />

            <div class="row">
                <div class="col s12 m5">
                    <div class="card">
                        <div class="card-content">

                            <div class="row">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">store</i>
                                    <asp:DropDownList ID="DdlShop" runat="server" CssClass="browser-default"></asp:DropDownList>
                                    <label class="active">Shop</label>
                                    <asp:RequiredFieldValidator ID="ReqShop" runat="server" ControlToValidate="DdlShop"
                                        InitialValue="" ErrorMessage="Shop is required." CssClass="red-text val-msg" />
                                </div>

                                <div class="input-field col s12">
                                    <i class="material-icons prefix">tag</i>
                                    <asp:TextBox ID="TxtPrefix" runat="server" MaxLength="10"></asp:TextBox>
                                    <label for="TxtPrefix">Prefix</label>
                                    <asp:RequiredFieldValidator ID="ReqPrefix" runat="server" ControlToValidate="TxtPrefix"
                                        ErrorMessage="Prefix is required." CssClass="red-text val-msg" />
                                </div>

                                <div class="input-field col s12">
                                    <i class="material-icons prefix">looks_one</i>
                                    <asp:TextBox ID="TxtLastNumber" runat="server" TextMode="Number"></asp:TextBox>
                                    <label for="TxtLastNumber">Last Number</label>
                                    <asp:RequiredFieldValidator ID="ReqLast" runat="server" ControlToValidate="TxtLastNumber"
                                        ErrorMessage="Last number is required." CssClass="red-text val-msg" />
                                </div>

                                <asp:HiddenField ID="HfShopId" runat="server" />

                                <div class="col s12" style="margin-top:8px">
                                    <asp:Button ID="BtnSave" runat="server" CssClass="btn" Text="Save" OnClick="BtnSave_Click" />
                                    <asp:Button ID="BtnNew" runat="server" CssClass="btn grey lighten-1" Text="New" OnClick="BtnNew_Click" />
                                    <asp:Button ID="BtnDelete" runat="server" CssClass="btn red lighten-1" Text="Delete" OnClick="BtnDelete_Click"
                                        OnClientClick="return confirm('Delete this record?');" />
                                </div>

                                <div class="col s12" style="margin-top:8px">
                                    <small class="grey-text">Primary key is <b>ShopId</b>; each shop can have one sequence.</small>
                                </div>
                            </div>

                        </div>
                    </div>
                </div>

                <!-- Grid -->
                <div class="col s12 m7">
                    <div class="card">
                        <div class="card-content">
                            <div class="row search-row" style="margin-bottom:0;">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="TxtSearch" runat="server" AutoPostBack="true" OnTextChanged="BtnSearch_Click" />
                                    <label for="TxtSearch">Search by shop name/code...</label>
                                </div>
                            </div>

                            <div class="responsive-table-wrapper">
                                <asp:GridView ID="GV" runat="server" CssClass="striped responsive-table"
                                    AutoGenerateColumns="false" AllowPaging="true" PageSize="10"
                                    OnPageIndexChanging="GV_PageIndexChanging"
                                    OnRowCommand="GV_RowCommand" DataKeyNames="ShopId">
                                    <Columns>
                                        <asp:ButtonField CommandName="select" Text="select" HeaderText="Select" />
                                        <asp:BoundField DataField="ShopId" HeaderText="ShopId" />
                                        <asp:BoundField DataField="Code" HeaderText="Shop Code" />
                                        <asp:BoundField DataField="Name" HeaderText="Shop Name" />
                                        <asp:BoundField DataField="Prefix" HeaderText="Prefix" />
                                        <asp:BoundField DataField="LastNumber" HeaderText="LastNumber" />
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
