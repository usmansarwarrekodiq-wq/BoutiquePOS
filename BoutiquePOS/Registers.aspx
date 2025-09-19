<%@ Page Title="Registers" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="Registers.aspx.cs" Inherits="BoutiquePOS.Registers" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server"></asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="SMP" runat="server" />
    <asp:UpdatePanel ID="UP1" runat="server">
        <ContentTemplate>
            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text text-darken-2" />

            <div class="row">
                <div class="col s12 m5">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">point_of_sale</i> Register</span>

                            <asp:HiddenField ID="HFId" runat="server" />

                            <div class="input-field">
                                <asp:DropDownList ID="DdlShop" runat="server" CssClass="browser-default"></asp:DropDownList>
                                <label class="active" for="DdlShop">Shop *</label>
                                <asp:RequiredFieldValidator ID="RFVShop" runat="server" ControlToValidate="DdlShop" InitialValue="" ErrorMessage="Shop is required." />
                            </div>

                            <div class="input-field">
                                <asp:TextBox ID="TxtCode" runat="server" MaxLength="20" CssClass="validate"></asp:TextBox>
                                <label for="TxtCode">Code *</label>
                                <asp:RequiredFieldValidator ID="RFVCode" runat="server" ControlToValidate="TxtCode" ErrorMessage="Code required." />
                            </div>

                            <div class="input-field">
                                <asp:TextBox ID="TxtName" runat="server" MaxLength="100" CssClass="validate"></asp:TextBox>
                                <label for="TxtName">Name *</label>
                                <asp:RequiredFieldValidator ID="RFVName" runat="server" ControlToValidate="TxtName" ErrorMessage="Name required." />
                            </div>

                            <div class="switch">
                                <label>Active
                                    <asp:CheckBox ID="ChkActive" runat="server" />
                                    <span class="lever"></span>
                                </label>
                            </div>

                            <div style="margin-top:10px;">
                                <asp:Button ID="BtnSave" runat="server" Text="Save" CssClass="btn" OnClick="BtnSave_Click" />
                                <asp:Button ID="BtnNew" runat="server" Text="New" CssClass="btn-flat" OnClick="BtnNew_Click" />
                                <asp:Button ID="BtnDelete" runat="server" Text="Delete" CssClass="btn red lighten-1" OnClick="BtnDelete_Click" />
                            </div>
                        </div>
                    </div>
                </div>

                <div class="col s12 m7">
                    <div class="card">
                        <div class="card-content">
                            <div class="row" style="margin-bottom:0;">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="TxtSearch" runat="server"></asp:TextBox>
                                    <label for="TxtSearch">Search by code or name</label>
                                </div>
                                <div class="col s12">
                                    <asp:Button ID="BtnSearch" runat="server" Text="Search" CssClass="btn" OnClick="BtnSearch_Click" />
                                </div>
                            </div>
                            <div class="responsive-table">
                                <asp:GridView ID="GV" runat="server" CssClass="highlight striped" AutoGenerateColumns="False"
                                    DataKeyNames="RegisterId" AllowPaging="true" PageSize="10"
                                    OnPageIndexChanging="GV_PageIndexChanging" OnSelectedIndexChanged="GV_SelectedIndexChanged">
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                        <asp:BoundField DataField="RegisterId" HeaderText="ID" />
                                        <asp:BoundField DataField="ShopName" HeaderText="Shop" />
                                        <asp:BoundField DataField="Code" HeaderText="Code" />
                                        <asp:BoundField DataField="Name" HeaderText="Name" />
                                        <asp:CheckBoxField DataField="IsActive" HeaderText="Active" />
                                    </Columns>
                                </asp:GridView>
                            </div>
                        </div>
                    </div>
                </div>
            </div>

            <script type="text/javascript">
                function Toast(msg) { M.toast({ html: msg }); }
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
                    M.updateTextFields();
                });
                document.addEventListener('DOMContentLoaded', function () { M.updateTextFields(); });
            </script>
        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
