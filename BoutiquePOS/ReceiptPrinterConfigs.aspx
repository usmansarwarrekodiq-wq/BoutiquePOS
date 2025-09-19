<%@ Page Title="Receipt Printer Configs" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="ReceiptPrinterConfigs.aspx.cs" Inherits="BoutiquePOS.ReceiptPrinterConfigs" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .form-row{margin-bottom:12px}
        .tight{margin-bottom:8px}
        .card-pad{padding:12px}
        .btn-row{display:flex;gap:8px;flex-wrap:wrap}
        .panel-note{padding:10px 12px}
        .grid-wrap{overflow:auto}
        .card-title i{margin-right:6px}
        .field-note{display:block;margin-top:-6px}
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="SMP" runat="server" />
    <asp:UpdatePanel ID="UP1" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <div class="card-panel blue lighten-5 panel-note">
                <i class="material-icons left">info</i>
                Pick a <b>Preset</b> (popular printers in Pakistan) to auto-fill <b>Name</b>, <b>Paper Width</b>, and <b>Chars/Line</b>. You can also type your own name with suggestions.
            </div>

            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text text-darken-2" />

            <div class="row">

                <!-- LEFT: Editor -->
                <div class="col s12 l5">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">print</i> Printer Config</span>

                            <asp:HiddenField ID="HFId" runat="server" />

                            <!-- Shop selector -->
                            <div class="card-panel card-pad">
                                <div class="input-field tight">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="TxtShopFilter" runat="server" AutoPostBack="true" OnTextChanged="TxtShopFilter_TextChanged"></asp:TextBox>
                                    <label for="TxtShopFilter">Filter Shops</label>
                                </div>
                                <div class="input-field tight">
                                    <asp:DropDownList ID="DdlShop" runat="server" CssClass="browser-default"></asp:DropDownList>
                                    <label class="active" for="DdlShop">Shop *</label>
                                    <asp:RequiredFieldValidator ID="RFVShop" runat="server" ControlToValidate="DdlShop" InitialValue="" ErrorMessage="Shop required." Display="Dynamic" />
                                </div>
                            </div>

                            <!-- Preset picker with search -->
                            <div class="card-panel card-pad">
                                <div class="row tight">
                                    <div class="col s12 m7">
                                        <div class="input-field tight">
                                            <i class="material-icons prefix">search</i>
                                            <asp:TextBox ID="TxtPresetFilter" runat="server" AutoPostBack="true" OnTextChanged="TxtPresetFilter_TextChanged"></asp:TextBox>
                                            <label for="TxtPresetFilter">Search Presets (type to filter)</label>
                                        </div>
                                    </div>
                                    <div class="col s12 m5">
                                        <div class="input-field tight">
                                            <asp:DropDownList ID="DdlPreset" runat="server" CssClass="browser-default"
                                                AutoPostBack="true" OnSelectedIndexChanged="DdlPreset_SelectedIndexChanged">
                                            </asp:DropDownList>
                                            <label class="active" for="DdlPreset">Thermal Printer Preset (Pakistan)</label>
                                        </div>
                                    </div>
                                </div>
                                <div class="right-align">
                                    <asp:Button ID="BtnApplyPreset" runat="server" Text="Apply Preset" CssClass="btn-small" OnClick="BtnApplyPreset_Click" />
                                </div>
                                <span class="helper-text field-note">Applies Name, Width &amp; Chars/Line; tweak if needed.</span>
                            </div>

                            <!-- Writable name with autofill suggestions -->
                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtPrinterName" runat="server" MaxLength="200"></asp:TextBox>
                                <label for="TxtPrinterName">Printer Name</label>
                                <!-- HTML5 datalist populated server-side -->
                                <asp:Literal ID="LitPrinterNameDatalist" runat="server" />
                            </div>

                            <div class="row tight">
                                <div class="col s12 m6">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtPaperWidth" runat="server"></asp:TextBox>
                                        <label for="TxtPaperWidth">Paper Width (mm) *</label>
                                        <asp:RequiredFieldValidator ID="RFVWidth" runat="server" ControlToValidate="TxtPaperWidth" ErrorMessage="Required." Display="Dynamic" />
                                        <asp:RegularExpressionValidator ID="REVWidth" runat="server" ControlToValidate="TxtPaperWidth" ValidationExpression="^\d+$" ErrorMessage="Whole number." Display="Dynamic" />
                                    </div>
                                </div>
                                <div class="col s12 m6">
                                    <div class="input-field">
                                        <asp:TextBox ID="TxtCharsPerLine" runat="server"></asp:TextBox>
                                        <label for="TxtCharsPerLine">Chars Per Line *</label>
                                        <asp:RequiredFieldValidator ID="RFVChars" runat="server" ControlToValidate="TxtCharsPerLine" ErrorMessage="Required." Display="Dynamic" />
                                        <asp:RegularExpressionValidator ID="REVChars" runat="server" ControlToValidate="TxtCharsPerLine" ValidationExpression="^\d+$" ErrorMessage="Whole number." Display="Dynamic" />
                                    </div>
                                </div>
                            </div>

                            <div style="margin-top:6px">
                                <label><asp:CheckBox ID="ChkDefault" runat="server" /><span>Default</span></label>
                            </div>

                            <div class="card-action btn-row">
                                <asp:Button ID="BtnSave" runat="server" Text="Save" CssClass="btn" OnClick="BtnSave_Click" />
                                <asp:Button ID="BtnNew" runat="server" Text="New" CssClass="btn-flat" OnClick="BtnNew_Click" />
                                <asp:Button ID="BtnDelete" runat="server" Text="Delete" CssClass="btn red lighten-1" OnClick="BtnDelete_Click" />
                            </div>

                            <div class="grey-text">
                                <i class="material-icons tiny">access_time</i>
                                <asp:Label ID="LblAudit" runat="server" />
                            </div>

                        </div>
                    </div>
                </div>

                <!-- RIGHT: Search + Grid -->
                <div class="col s12 l7">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">search</i> Find Configs</span>

                            <div class="row tight">
                                <div class="input-field col s12 m8">
                                    <i class="material-icons prefix">filter_alt</i>
                                    <asp:TextBox ID="TxtSearch" runat="server"></asp:TextBox>
                                    <label for="TxtSearch">Search by shop/printer</label>
                                </div>
                                <div class="col s12 m4">
                                    <asp:Button ID="BtnSearch" runat="server" Text="Search" CssClass="btn" OnClick="BtnSearch_Click" />
                                </div>
                            </div>

                            <div class="responsive-table grid-wrap">
                                <asp:GridView ID="GV" runat="server" CssClass="highlight striped" AutoGenerateColumns="False"
                                    DataKeyNames="ConfigId" AllowPaging="true" PageSize="12"
                                    OnPageIndexChanging="GV_PageIndexChanging" OnSelectedIndexChanged="GV_SelectedIndexChanged">
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                        <asp:BoundField DataField="ConfigId" HeaderText="ID" />
                                        <asp:BoundField DataField="ShopName" HeaderText="Shop" />
                                        <asp:BoundField DataField="PrinterName" HeaderText="Printer" />
                                        <asp:BoundField DataField="PaperWidthMm" HeaderText="Width (mm)" />
                                        <asp:BoundField DataField="CharsPerLine" HeaderText="Chars/Line" />
                                        <asp:CheckBoxField DataField="IsDefault" HeaderText="Default" />
                                        <asp:BoundField DataField="CreatedAtUtc" HeaderText="Created (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" />
                                    </Columns>
                                </asp:GridView>
                            </div>

                        </div>
                    </div>
                </div>

            </div>

            <script type="text/javascript">
                function Toast(msg) { M.toast({ html: msg }); }
                function afterAjax() { M.updateTextFields(); }
                document.addEventListener('DOMContentLoaded', afterAjax);
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(afterAjax);
            </script>

        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
