<%@ Page Title="Receipt Settings" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="ReceiptSettings.aspx.cs" Inherits="BoutiquePOS.Web.ReceiptSettings" %>
<asp:Content ID="Head" ContentPlaceHolderID="HeadContent" runat="server">
    <link href="https://fonts.googleapis.com/icon?family=Material+Icons" rel="stylesheet" />
</asp:Content>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
    <div class="card">
        <div class="card-content">
            <span class="card-title"><i class="material-icons left">print</i> Thermal Receipt Settings</span>
            <div class="row">
                <div class="input-field col s3">
                    <asp:TextBox ID="TxtShopId" runat="server" Text="1"></asp:TextBox>
                    <label for="TxtShopId" class="active">ShopId</label>
                </div>
                <div class="input-field col s9">
                    <asp:TextBox ID="TxtPrinterName" runat="server" placeholder="(optional)"></asp:TextBox>
                    <label for="TxtPrinterName" class="active">Printer Name (note only)</label>
                    <span class="helper-text">Browser can’t auto-pick printers; this is a label for your team.</span>
                </div>

                <div class="input-field col s3">
                    <asp:DropDownList ID="DdlPaper" runat="server" CssClass="browser-default">
                        <asp:ListItem Text="58 mm" Value="58" />
                        <asp:ListItem Text="80 mm" Value="80" />
                    </asp:DropDownList>
                    <small class="muted">Paper width</small>
                </div>
                <div class="input-field col s3">
                    <asp:TextBox ID="TxtChars" runat="server" Text="32"></asp:TextBox>
                    <label for="TxtChars" class="active">Chars / line (32 for 58mm, 48 for 80mm)</label>
                </div>
                <div class="input-field col s3">
                    <asp:TextBox ID="TxtCurrency" runat="server" Text="₨"></asp:TextBox>
                    <label for="TxtCurrency" class="active">Currency symbol</label>
                </div>
                <div class="input-field col s3">
                    <asp:TextBox ID="TxtLogoUrl" runat="server" placeholder="/assets/logo.png"></asp:TextBox>
                    <label for="TxtLogoUrl" class="active">Logo URL</label>
                </div>

                <div class="input-field col s6">
                    <asp:TextBox ID="TxtHeader1" runat="server" placeholder="Boutique Name"></asp:TextBox>
                    <label for="TxtHeader1" class="active">Header Line 1</label>
                </div>
                <div class="input-field col s6">
                    <asp:TextBox ID="TxtHeader2" runat="server" placeholder="Tagline"></asp:TextBox>
                    <label for="TxtHeader2" class="active">Header Line 2</label>
                </div>

                <div class="input-field col s8">
                    <asp:TextBox ID="TxtAddress" runat="server" placeholder="Address line"></asp:TextBox>
                    <label for="TxtAddress" class="active">Address</label>
                </div>
                <div class="input-field col s4">
                    <asp:TextBox ID="TxtPhone" runat="server" placeholder="+92..."></asp:TextBox>
                    <label for="TxtPhone" class="active">Phone</label>
                </div>

                <div class="input-field col s4">
                    <asp:TextBox ID="TxtFooter1" runat="server" placeholder="Thanks for shopping!"></asp:TextBox>
                    <label for="TxtFooter1" class="active">Footer Line 1</label>
                </div>
                <div class="input-field col s4">
                    <asp:TextBox ID="TxtFooter2" runat="server" placeholder="No refunds without receipt"></asp:TextBox>
                    <label for="TxtFooter2" class="active">Footer Line 2</label>
                </div>
                <div class="input-field col s4">
                    <asp:TextBox ID="TxtFooter3" runat="server" placeholder="Follow us @boutique"></asp:TextBox>
                    <label for="TxtFooter3" class="active">Footer Line 3</label>
                </div>
            </div>
        </div>
        <div class="card-action right-align">
            <asp:Button ID="BtnLoad" runat="server" CssClass="btn-flat" Text="Load" OnClick="BtnLoad_Click" />
            <asp:Button ID="BtnSave" runat="server" CssClass="btn teal" Text="Save Settings" OnClick="BtnSave_Click" />
            <asp:Label ID="LblMsg" runat="server" CssClass="right" />
        </div>
    </div>
</asp:Content>
