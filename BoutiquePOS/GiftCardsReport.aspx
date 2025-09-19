<%@ Page Title="Gift Cards" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="GiftCardsReport.aspx.cs" Inherits="BoutiquePOS.Web.Reports.GiftCardsReport" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

  <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />

  <style>
    /* §7: fix Materialize icon/label overlap */
    .input-field .prefix ~ input,
    .input-field .prefix ~ .select-wrapper input.select-dropdown { margin-left: 3rem; }
    .input-field .prefix ~ label { left: 3rem; }
    .toolbar .btn, .toolbar .btn-flat { margin-right: 6px; }
    .notes { color:#757575; font-size:.9rem; }
    .section-title { margin: 8px 0 4px; font-weight:600; }
    .chip-status { padding: 0 10px; border-radius: 16px; display:inline-block; font-size:.85rem; }
    .active-chip { background:#e8f5e9; color:#2e7d32; }
    .expired-chip{ background:#ffebee; color:#c62828; }
  </style>

  <asp:UpdatePanel ID="up1" runat="server" UpdateMode="Conditional">
    <ContentTemplate>

      <!-- Quick help FIRST (on top) -->
      <div class="row">
        <div class="col s12 m7">
          <div class="card">
            <div class="card-content">
              <span class="card-title"><i class="material-icons left">help_outline</i>How to use</span>
              <ol class="grey-text text-darken-1" style="padding-left:18px">
                <li>Use the <b>Directory</b> to see balances & expiries. Search by code.</li>
                <li>Set a <b>Date Range</b> (defaults to last 7 days) to list transactions.</li>
                <li>Filter by specific <b>Gift Card</b> and <b>Status</b> (Any/Active/Expired).</li>
                <li>Click <b>Apply</b> to refresh; <b>Clear</b> resets filters.</li>
                <li><b>CSV</b>/<b>PDF</b>/<b>Print</b> export both sections with branding and totals.</li>
              </ol>
              <small class="grey-text">
                Note: A card is <b>Expired</b> if <b>ExpiryDateUtc</b> is not null and earlier than today (UTC).
              </small>
            </div>
          </div>
        </div>
      </div>

      <!-- Filters -->
      <div class="row">
        <div class="col s12">
          <div class="card">
            <div class="card-content">
              <span class="card-title"><i class="material-icons left">card_giftcard</i>Gift Cards</span>

              <div class="row">
                <!-- From -->
                <div class="input-field col s12 m3">
                  <i class="material-icons prefix">event</i>
                  <asp:TextBox ID="txtFrom" runat="server" CssClass="datepicker" />
                  <label for="txtFrom">From (UTC)</label>
                </div>
                <!-- To -->
                <div class="input-field col s12 m3">
                  <i class="material-icons prefix">event</i>
                  <asp:TextBox ID="txtTo" runat="server" CssClass="datepicker" />
                  <label for="txtTo">To (UTC)</label>
                </div>

                <!-- Gift Card -->
                <div class="input-field col s12 m3">
                  <i class="material-icons prefix">confirmation_number</i>
                  <asp:DropDownList ID="ddlGiftCard" runat="server" CssClass="browser-default" />
                  <label class="active">Gift Card</label>
                </div>

                <!-- Status -->
                <div class="input-field col s12 m3">
                  <i class="material-icons prefix">flag</i>
                  <asp:DropDownList ID="ddlStatus" runat="server" CssClass="browser-default" />
                  <label class="active">Status</label>
                </div>
              </div>

              <div class="row">
                <!-- Search -->
                <div class="input-field col s12">
                  <i class="material-icons prefix">search</i>
                  <asp:TextBox ID="txtSearch" runat="server" MaxLength="100" />
                  <label for="txtSearch">Search (Gift Card Code)</label>
                </div>
              </div>

              <!-- Toolbar -->
              <div class="row toolbar">
                <div class="col s12">
                  <asp:Button ID="btnApply" runat="server" CssClass="btn waves-effect" Text="Apply" OnClick="btnApply_Click" />
                  <asp:Button ID="btnClear" runat="server" CssClass="btn-flat waves-effect" Text="Clear" OnClick="btnClear_Click" />
                  <asp:Button ID="btnCsv"   runat="server" CssClass="btn waves-effect" Text="CSV"   OnClick="btnCsv_Click"   CausesValidation="false" UseSubmitBehavior="true" />
                  <asp:Button ID="btnPdf"   runat="server" CssClass="btn waves-effect" Text="PDF"   OnClick="btnPdf_Click"   CausesValidation="false" UseSubmitBehavior="true" />
                  <asp:Button ID="btnPrint" runat="server" CssClass="btn waves-effect" Text="Print" OnClick="btnPrint_Click" CausesValidation="false" UseSubmitBehavior="true" />
                </div>
              </div>

              <asp:ValidationSummary ID="vs" runat="server" CssClass="red-text text-darken-2" DisplayMode="BulletList" />
              <div class="notes">Directory shows current balances; Transactions are limited by date range and optional gift card filter.</div>

            </div>
          </div>
        </div>
      </div>

      <!-- Section A: Directory -->
      <div class="row">
        <div class="col s12">
          <div class="section-title">A) Gift Cards Directory</div>
          <asp:GridView ID="gvCards" runat="server" CssClass="responsive-table highlight"
            AutoGenerateColumns="False" AllowPaging="true" PageSize="25"
            OnPageIndexChanging="gvCards_PageIndexChanging" OnRowDataBound="gvCards_RowDataBound" OnDataBound="gv_DataBound">
            <Columns>
              <asp:BoundField DataField="Code" HeaderText="Code" />
              <asp:BoundField DataField="IssuedAtUtc" HeaderText="Created (UTC)" DataFormatString="{0:yyyy-MM-dd}" HtmlEncode="false" />
              <asp:BoundField DataField="InitialAmount" HeaderText="Initial Value" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="Balance" HeaderText="Balance" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="ExpiresAtUtc" HeaderText="Expiry (UTC)" DataFormatString="{0:yyyy-MM-dd}" HtmlEncode="false" />
              <asp:BoundField DataField="StatusText" HeaderText="Status" />
            </Columns>
          </asp:GridView>
        </div>
      </div>

      <!-- Section B: Transactions -->
      <div class="row">
        <div class="col s12">
          <div class="section-title">B) Gift Card Transactions</div>
          <asp:GridView ID="gvTxns" runat="server" CssClass="responsive-table highlight"
            AutoGenerateColumns="False" AllowPaging="true" PageSize="25"
            OnPageIndexChanging="gvTxns_PageIndexChanging" OnDataBound="gv_DataBound">
            <Columns>
              <asp:BoundField DataField="CreatedAtUtc" HeaderText="When (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" HtmlEncode="false" />
              <asp:BoundField DataField="Code" HeaderText="Gift Card" />
              <asp:BoundField DataField="TxnType" HeaderText="Type" />
              <asp:BoundField DataField="Amount" HeaderText="Amount" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="Reference" HeaderText="Ref/Note" />
            </Columns>
          </asp:GridView>
        </div>
      </div>

      <!-- §8 re-init after partial postbacks -->
      <script type="text/javascript">
        function initMaterialize() {
          var selects = document.querySelectorAll('select'); M.FormSelect.init(selects);
          var dates = document.querySelectorAll('.datepicker'); M.Datepicker.init(dates, { format: 'yyyy-mm-dd' });
          M.updateTextFields();
        }
        if (typeof (Sys) !== 'undefined' && Sys.WebForms) {
          Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () { initMaterialize(); });
        }
        document.addEventListener('DOMContentLoaded', initMaterialize);
        function Toast(message) { M.toast({ html: message }); }
      </script>

    </ContentTemplate>

 
    <Triggers>
      <asp:PostBackTrigger ControlID="btnCsv" />
      <asp:PostBackTrigger ControlID="btnPdf" />
      <asp:PostBackTrigger ControlID="btnPrint" />
    </Triggers>
  </asp:UpdatePanel>
</asp:Content>
