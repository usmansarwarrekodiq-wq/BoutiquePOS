<%@ Page Title="Receipts" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="Receipts.aspx.cs" Inherits="BoutiquePOS.Receipts" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .form-row{margin-bottom:12px}
        .tight{margin-bottom:8px}
        .card-pad{padding:12px}
        .btn-row{display:flex;gap:8px;flex-wrap:wrap}
        .field-note{margin-top:-8px;display:block}
        .panel-note{padding:10px 12px}
        .card-title i{margin-right:6px}
        .grid-wrap{overflow:auto}
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="SMP" runat="server" />
    <asp:UpdatePanel ID="UP1" runat="server" UpdateMode="Conditional">
        <ContentTemplate>

            <div class="card-panel blue lighten-5 panel-note">
                <i class="material-icons left">info</i>
                <b>Tip:</b> Pick a sale, and we'll auto-fill <b>Sent To</b> from the customer and auto-generate the receipt payload.
            </div>

            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text text-darken-2" />

            <div class="row">

                <!-- LEFT: Editor -->
                <div class="col s12 l5">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">receipt_long</i> Receipt</span>

                            <asp:HiddenField ID="HFId" runat="server" />

                            <!-- Sale selector (filter + dropdown) -->
                            <div class="card-panel card-pad">
                                <div class="input-field tight">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="TxtSaleFilter" runat="server" AutoPostBack="true" OnTextChanged="TxtSaleFilter_TextChanged"></asp:TextBox>
                                    <label for="TxtSaleFilter">Find Sale (Doc No / Customer / Phone / Email)</label>
                                    <span class="helper-text field-note">Type to filter recent sales</span>
                                </div>
                                <div class="input-field tight">
                                    <asp:DropDownList ID="DdlSale" runat="server" CssClass="browser-default"
                                        AutoPostBack="true" OnSelectedIndexChanged="DdlSale_SelectedIndexChanged"></asp:DropDownList>
                                    <label class="active" for="DdlSale">Sale *</label>
                                    <asp:RequiredFieldValidator ID="RFVSale" runat="server" ControlToValidate="DdlSale" InitialValue="" ErrorMessage="Sale is required." Display="Dynamic" />
                                </div>

                                <!-- Auto options -->
                                <div class="row tight">
                                    <div class="col s12 m6">
                                        <label>
                                            <asp:CheckBox ID="ChkUseCustomer" runat="server" Checked="true" />
                                            <span>Use customer's contact for <b>Sent To</b></span>
                                        </label>
                                    </div>
                                    <div class="col s12 m6">
                                        <label>
                                            <asp:CheckBox ID="ChkAutoPayload" runat="server" Checked="true" />
                                            <span>Auto-generate <b>Payload</b></span>
                                        </label>
                                    </div>
                                </div>
                            </div>

                            <!-- Channel + Format -->
                            <div class="row tight">
                                <div class="col s12 m6">
                                    <div class="input-field">
                                        <asp:DropDownList ID="DdlChannel" runat="server" CssClass="browser-default"
                                            AutoPostBack="true" OnSelectedIndexChanged="DdlChannel_SelectedIndexChanged">
                                            <asp:ListItem Text="EMAIL" Value="EMAIL" />
                                            <asp:ListItem Text="SMS" Value="SMS" />
                                            <asp:ListItem Text="PRINT" Value="PRINT" />
                                            <asp:ListItem Text="OTHER" Value="OTHER" />
                                        </asp:DropDownList>
                                        <label class="active" for="DdlChannel">Channel *</label>
                                    </div>
                                </div>
                                <div class="col s12 m6">
                                    <div class="input-field">
                                        <asp:DropDownList ID="DdlFormat" runat="server" CssClass="browser-default"
                                            AutoPostBack="true" OnSelectedIndexChanged="DdlFormat_SelectedIndexChanged">
                                            <asp:ListItem Text="HTML" Value="HTML" />
                                            <asp:ListItem Text="TEXT" Value="TEXT" />
                                            <asp:ListItem Text="JSON" Value="JSON" />
                                        </asp:DropDownList>
                                        <label class="active" for="DdlFormat">Payload Format *</label>
                                    </div>
                                </div>
                            </div>

                            <!-- SentTo -->
                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtSentTo" runat="server" MaxLength="120"></asp:TextBox>
                                <label for="TxtSentTo">Sent To (email/phone)</label>
                                <span class="helper-text">Will auto-fill from customer if available and enabled</span>
                            </div>

                            <!-- Payload -->
                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtPayload" runat="server" TextMode="MultiLine" Rows="6"></asp:TextBox>
                                <label for="TxtPayload">Payload *</label>
                                <asp:RequiredFieldValidator ID="RFVPayload" runat="server" ControlToValidate="TxtPayload" ErrorMessage="Payload is required." Display="Dynamic" />
                                <div class="right-align" style="margin-top:6px;">
                                    <asp:Button ID="BtnRegen" runat="server" Text="Regenerate Payload" CssClass="btn-small" OnClick="BtnRegen_Click" />
                                </div>
                            </div>

                            <div class="card-action btn-row">
                                <asp:Button ID="BtnSave" runat="server" Text="Save" CssClass="btn" OnClick="BtnSave_Click" />
                                <asp:Button ID="BtnNew" runat="server" Text="New" CssClass="btn-flat" OnClick="BtnNew_Click" />
                                <asp:Button ID="BtnDelete" runat="server" Text="Delete" CssClass="btn red lighten-1" OnClick="BtnDelete_Click" />
                            </div>

                            <div class="grey-text">
                                <i class="material-icons tiny">access_time</i>
                                <asp:Label ID="LblCreated" runat="server" />
                            </div>

                        </div>
                    </div>
                </div>

                <!-- RIGHT: Search + Grid -->
                <div class="col s12 l7">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons">search</i> Find Receipts</span>

                            <div class="row tight">
                                <div class="input-field col s12 m8">
                                    <i class="material-icons prefix">filter_alt</i>
                                    <asp:TextBox ID="TxtSearch" runat="server"></asp:TextBox>
                                    <label for="TxtSearch">Search by Doc No / Channel / Sent To</label>
                                </div>
                                <div class="col s12 m4">
                                    <asp:Button ID="BtnSearch" runat="server" Text="Search" CssClass="btn" OnClick="BtnSearch_Click" />
                                </div>
                            </div>

                            <div class="responsive-table grid-wrap">
                                <asp:GridView ID="GV" runat="server" CssClass="highlight striped" AutoGenerateColumns="False"
                                    DataKeyNames="ReceiptId" AllowPaging="true" PageSize="12"
                                    OnPageIndexChanging="GV_PageIndexChanging" OnSelectedIndexChanged="GV_SelectedIndexChanged">
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                        <asp:BoundField DataField="ReceiptId" HeaderText="ID" />
                                        <asp:BoundField DataField="DocNo" HeaderText="Sale Doc No" />
                                        <asp:BoundField DataField="Channel" HeaderText="Channel" />
                                        <asp:BoundField DataField="PayloadFormat" HeaderText="Format" />
                                        <asp:BoundField DataField="SentTo" HeaderText="Sent To" />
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
