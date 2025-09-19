<%@ Page Title="Gift Cards" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="GiftCards.aspx.cs" Inherits="BoutiquePOS.GiftCards" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .form-row { margin-bottom: 12px; }
        .muted { color: #777; font-size: 0.9rem; }
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="SMP" runat="server" />
    <asp:UpdatePanel ID="UP1" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text text-darken-2" />

            <div class="row">
                <!-- LEFT: Gift Card form -->
                <div class="col s12 m5">
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">card_giftcard</i> Gift Card</span>

                            <asp:HiddenField ID="HFId" runat="server" />

                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtCode" runat="server" MaxLength="40" CssClass="validate"></asp:TextBox>
                                <label for="TxtCode">Code *</label>
                                <asp:RequiredFieldValidator ID="RFVCode" runat="server" ControlToValidate="TxtCode" ErrorMessage="Code required." Display="Dynamic" />
                            </div>

                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtInitial" runat="server"></asp:TextBox>
                                <label for="TxtInitial">Initial Amount *</label>
                                <asp:RequiredFieldValidator ID="RFVInitial" runat="server" ControlToValidate="TxtInitial" ErrorMessage="Initial amount required." Display="Dynamic" />
                                <asp:RegularExpressionValidator ID="REVInitial" runat="server" ControlToValidate="TxtInitial" ValidationExpression="^\d+(\.\d{1,4})?$" ErrorMessage="Invalid amount." Display="Dynamic" />
                            </div>

                            <div class="input-field form-row">
                                <asp:TextBox ID="TxtBalance" runat="server"></asp:TextBox>
                                <label for="TxtBalance">Balance *</label>
                                <asp:RequiredFieldValidator ID="RFVBalance" runat="server" ControlToValidate="TxtBalance" ErrorMessage="Balance required." Display="Dynamic" />
                                <asp:RegularExpressionValidator ID="REVBalance" runat="server" ControlToValidate="TxtBalance" ValidationExpression="^\d+(\.\d{1,4})?$" ErrorMessage="Invalid amount." Display="Dynamic" />
                            </div>

                          <!-- Expiry (calendar + optional time) -->
<div class="row" style="margin:0;">
  <div class="input-field col s7">
    <asp:TextBox ID="TxtExpDate" runat="server" CssClass="datepicker validate"></asp:TextBox>
    <label for="TxtExpDate">Expires Date (UTC, optional)</label>
  </div>
  <div class="input-field col s5">
    <asp:TextBox ID="TxtExpTime" runat="server" CssClass="timepicker validate"></asp:TextBox>
    <label for="TxtExpTime">Time (HH:mm, optional)</label>
  </div>
</div>
<span class="grey-text text-darken-1" style="font-size:.9rem;">
  If time is empty, we’ll use <b>23:59:59</b> for the selected date (UTC).
</span>

                            <!-- Selected Customer (auto-filled) -->
                            <div class="card grey lighten-5" style="margin-bottom:12px;">
                                <div class="card-content" style="padding:12px;">
                                    <span class="muted"><i class="material-icons tiny">person</i> Issued To (Customer)</span>
                                    <div class="form-row" style="margin-top:8px;">
                                        <asp:TextBox ID="TxtCustomerId" runat="server" CssClass="validate" MaxLength="10"></asp:TextBox>
                                        <label for="TxtCustomerId">CustomerId (optional)</label>
                                    </div>
                                    <div class="form-row">
                                        <asp:Button ID="BtnLoadCustomer" runat="server" Text="Load by ID" CssClass="btn-small" OnClick="BtnLoadCustomer_Click" />
                                        <asp:Button ID="BtnClearCustomer" runat="server" Text="Clear" CssClass="btn-flat" OnClick="BtnClearCustomer_Click" />
                                    </div>
                                    <div>
                                        <div><b>Name:</b> <asp:Label ID="LblCustName" runat="server" Text="-"></asp:Label></div>
                                        <div><b>Email:</b> <asp:Label ID="LblCustEmail" runat="server" Text="-"></asp:Label></div>
                                        <div><b>Phone:</b> <asp:Label ID="LblCustPhone" runat="server" Text="-"></asp:Label></div>
                                    </div>
                                </div>
                            </div>

                            <div class="switch form-row">
                                <label>Active
                                    <asp:CheckBox ID="ChkActive" runat="server" />
                                    <span class="lever"></span>
                                </label>
                            </div>

                            <div class="form-row">
                                <asp:Button ID="BtnSave" runat="server" Text="Save" CssClass="btn" OnClick="BtnSave_Click" />
                                <asp:Button ID="BtnNew" runat="server" Text="New" CssClass="btn-flat" OnClick="BtnNew_Click" />
                                <asp:Button ID="BtnDelete" runat="server" Text="Delete" CssClass="btn red lighten-1" OnClick="BtnDelete_Click" />
                            </div>
                        </div>
                    </div>
                </div>

                <!-- RIGHT: Search + list (customers and gift cards grid tabs-like stacked) -->
                <div class="col s12 m7">
                    <!-- Customer search -->
                    <div class="card">
                        <div class="card-content">
                            <span class="card-title"><i class="material-icons left">search</i> Find Customer</span>
                            <div class="row" style="margin-bottom:0;">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">person_search</i>
                                    <asp:TextBox ID="TxtCustSearch" runat="server" MaxLength="120"></asp:TextBox>
                                    <label for="TxtCustSearch">Search name / email / phone</label>
                                </div>
                                <div class="col s12">
                                    <asp:Button ID="BtnCustSearch" runat="server" Text="Search" CssClass="btn" OnClick="BtnCustSearch_Click" />
                                </div>
                            </div>
                            <div class="responsive-table">
                                <asp:GridView ID="GVCust" runat="server" CssClass="highlight striped" AutoGenerateColumns="False"
                                    DataKeyNames="CustomerId" AllowPaging="true" PageSize="5"
                                    OnPageIndexChanging="GVCust_PageIndexChanging" OnSelectedIndexChanged="GVCust_SelectedIndexChanged">
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="true" SelectText="Use" />
                                        <asp:BoundField DataField="CustomerId" HeaderText="ID" />
                                        <asp:BoundField DataField="FirstName" HeaderText="First" />
                                        <asp:BoundField DataField="LastName" HeaderText="Last" />
                                        <asp:BoundField DataField="Email" HeaderText="Email" />
                                        <asp:BoundField DataField="Phone" HeaderText="Phone" />
                                    </Columns>
                                </asp:GridView>
                            </div>
                        </div>
                    </div>

                    <!-- Gift cards grid -->
                    <div class="card">
                        <div class="card-content">
                            <div class="row" style="margin-bottom:0;">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="TxtSearch" runat="server"></asp:TextBox>
                                    <label for="TxtSearch">Search gift cards by code</label>
                                </div>
                                <div class="col s12">
                                    <asp:Button ID="BtnSearch" runat="server" Text="Search" CssClass="btn" OnClick="BtnSearch_Click" />
                                </div>
                            </div>
                            <div class="responsive-table">
                                <asp:GridView ID="GV" runat="server" CssClass="highlight striped" AutoGenerateColumns="False"
                                    DataKeyNames="GiftCardId" AllowPaging="true" PageSize="10"
                                    OnPageIndexChanging="GV_PageIndexChanging" OnSelectedIndexChanged="GV_SelectedIndexChanged">
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                        <asp:BoundField DataField="GiftCardId" HeaderText="ID" />
                                        <asp:BoundField DataField="Code" HeaderText="Code" />
                                        <asp:BoundField DataField="InitialAmount" HeaderText="Initial" />
                                        <asp:BoundField DataField="Balance" HeaderText="Balance" />
                                        <asp:BoundField DataField="ExpiresAtUtc" HeaderText="Expires" DataFormatString="{0:yyyy-MM-dd HH:mm}" />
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


                function Toast(msg) { M.toast({ html: msg }); }

                function initPickers() {
                    var dps = document.querySelectorAll('.datepicker');
                    M.Datepicker.init(dps, {
                        format: 'yyyy-mm-dd',
                        autoClose: true,
                        showClearBtn: true
                    });
                    var tps = document.querySelectorAll('.timepicker');
                    M.Timepicker.init(tps, {
                        twelveHour: false,
                        autoClose: true,
                        showClearBtn: true
                    });
                    M.updateTextFields();
                }


                document.addEventListener('DOMContentLoaded', initPickers);
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
                    initPickers();
                });

            </script>
        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
