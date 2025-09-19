<%@ Page Title="Payments Breakdown" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="PaymentsBreakdownReport.aspx.cs" Inherits="BoutiquePOS.Web.Reports.PaymentsBreakdownReport" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

  <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />

  <style>
    /* §7: fix Materialize icon/label overlap */
    .input-field .prefix ~ input,
    .input-field .prefix ~ .select-wrapper input.select-dropdown { margin-left: 3rem; }
    .input-field .prefix ~ label { left: 3rem; }
    .toolbar .btn, .toolbar .btn-flat { margin-right: 6px; }
    .notes { color: #757575; font-size: .9rem; }
    .section-title { margin: 8px 0 4px; font-weight: 600; }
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
                <li>Select a <b>Date Range</b> (defaults to last 7 days).</li>
                <li>Optionally filter by <b>Shop</b>, <b>Register</b>, <b>Cashier</b>, and <b>Payment Method</b>.</li>
                <li>Click <b>Apply</b> to refresh; <b>Clear</b> resets filters.</li>
                <li><b>CSV</b>/<b>PDF</b>/<b>Print</b> export the two sections: (1) Payments by Method, (2) Shift Over/Short.</li>
              </ol>
              <small class="grey-text">Note: Cash vs Non-cash derived from PaymentMethod.IsCash; Over/Short = ClosingCash − (OpeningFloat + net cash txns).</small>
            </div>
          </div>
        </div>
      </div>

      <!-- Filters -->
      <div class="row">
        <div class="col s12">
          <div class="card">
            <div class="card-content">
              <span class="card-title"><i class="material-icons left">payments</i>Payments Breakdown</span>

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
                <!-- Shop -->
                <div class="input-field col s12 m3">
                  <i class="material-icons prefix">store</i>
                  <asp:DropDownList ID="ddlShop" runat="server" CssClass="browser-default"
                    AutoPostBack="true" OnSelectedIndexChanged="ddlShop_SelectedIndexChanged" />
                  <label class="active">Shop</label>
                </div>
                <!-- Register -->
                <div class="input-field col s12 m3">
                  <i class="material-icons prefix">point_of_sale</i>
                  <asp:DropDownList ID="ddlRegister" runat="server" CssClass="browser-default" />
                  <label class="active">Register</label>
                </div>
              </div>

              <div class="row">
                <!-- Cashier -->
                <div class="input-field col s12 m3">
                  <i class="material-icons prefix">person</i>
                  <asp:DropDownList ID="ddlCashier" runat="server" CssClass="browser-default" />
                  <label class="active">Cashier</label>
                </div>
                <!-- Payment Method -->
                <div class="input-field col s12 m3">
                  <i class="material-icons prefix">credit_card</i>
                  <asp:DropDownList ID="ddlPaymentMethod" runat="server" CssClass="browser-default" />
                  <label class="active">Payment Method</label>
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
              <div class="notes">Exports reflect current filters. Default range is last 7 days.</div>

            </div>
          </div>
        </div>
      </div>

      <!-- Section A: Payments by Method -->
      <div class="row">
        <div class="col s12">
          <div class="section-title">A) Payments by Method</div>
          <asp:GridView ID="gvMethods" runat="server" CssClass="responsive-table highlight"
            AutoGenerateColumns="False" AllowPaging="true" PageSize="25"
            OnPageIndexChanging="gvMethods_PageIndexChanging" OnDataBound="gv_DataBound">
            <Columns>
              <asp:BoundField DataField="PaymentMethodName" HeaderText="Payment Method" />
              <asp:BoundField DataField="IsCash" HeaderText="Cash?" />
              <asp:BoundField DataField="TxnCount" HeaderText="Payments" DataFormatString="{0:N0}" HtmlEncode="false" />
              <asp:BoundField DataField="AmountTotal" HeaderText="Amount" DataFormatString="{0:N2}" HtmlEncode="false" />
            </Columns>
          </asp:GridView>
        </div>
      </div>

      <!-- Section B: Shift Over/Short -->
      <div class="row">
        <div class="col s12">
          <div class="section-title">B) Shift Over/Short</div>
          <asp:GridView ID="gvShifts" runat="server" CssClass="responsive-table highlight"
            AutoGenerateColumns="False" AllowPaging="true" PageSize="25"
            OnPageIndexChanging="gvShifts_PageIndexChanging" OnDataBound="gv_DataBound">
            <Columns>
              <asp:BoundField DataField="ShopName" HeaderText="Shop" />
              <asp:BoundField DataField="RegisterName" HeaderText="Register" />
              <asp:BoundField DataField="ShiftId" HeaderText="Shift #" />
              <asp:BoundField DataField="OpenedAtUtc" HeaderText="Opened (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" HtmlEncode="false" />
              <asp:BoundField DataField="ClosedAtUtc" HeaderText="Closed (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" HtmlEncode="false" />
              <asp:BoundField DataField="OpeningFloat" HeaderText="Opening Float" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="NetCash" HeaderText="Net Cash Txns" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="ExpectedCash" HeaderText="Expected Cash" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="ClosingCash" HeaderText="Closing Cash" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="OverShort" HeaderText="Over/(Short)" DataFormatString="{0:N2}" HtmlEncode="false" />
            </Columns>
          </asp:GridView>
        </div>
      </div>

      <!-- §8 re-init after partial postbacks -->
      <script type="text/javascript">
        function initMaterialize() {
          var elems = document.querySelectorAll('select'); M.FormSelect.init(elems);
          var dateElems = document.querySelectorAll('.datepicker'); M.Datepicker.init(dateElems, { format: 'yyyy-mm-dd' });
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
