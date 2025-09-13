<%@ Page Title="Home" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="BoutiquePOS._Default" %>
<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="card">
        <div class="card-content">
            <span class="card-title">Welcome</span>
            <p>This is your Boutique POS starter. Use the buttons below to verify DB connectivity and run a sample Z-report.</p>
        </div>
        <div class="card-action">
            <asp:Button ID="BtnPing" runat="server" Text="Ping DB" CssClass="btn" OnClick="BtnPing_Click" />
            <asp:Button ID="BtnZ" runat="server" Text="Run Z-Report (UTC Today)" CssClass="btn teal darken-2" OnClick="BtnZ_Click" />
            <asp:Label ID="LblOut" runat="server" CssClass="right" />
        </div>
    </div>
</asp:Content>