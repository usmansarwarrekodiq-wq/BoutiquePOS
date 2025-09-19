<%@ Page Title="Z-Read / X-Read" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="ZReadXReadReport.aspx.cs" Inherits="BoutiquePOS.Web.Reports.ZReadXReadReport" %>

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
  </style>

  <asp:UpdatePanel ID="up1" runat="server" UpdateMode="Conditional">
    <ContentTemplate>

      <!-- Quick help FIRST (top) -->
      <div class="row">
        <div class="col s12 m7">
          <div class="card">
            <div class="card-content">
              <span class="card-title"><i class="material-icons left">help_outline</i>How to use</span>
              <ol class="grey-text text-darken-1" style="padding-left:18px">
                <li>Select a <b>Date Range</b> (defaults to last 7 days).</li>
                <li>Filter by <b>Shop</b> → <b>Register</b> and <b>Cashier</b>.</li>
                <li>Search by Shift Id / Register / Cashier.</li>
                <li>Click <b>Apply</b> to refresh; <b>Clear</b> resets filters.</li>
                <li><b>CSV</b>/<b>PDF</b>/<b>Print</b> export with branding and totals.</li>
              </ol>
              <small class="grey-text">
                Z-Read = end-of-shift snapshot; X-Read = interim. Over/Short is taken from <b>Shift.OverShort</b> if available.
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
              <span class="card-title"><i class="material-icons left">receipt_long</i>Z-Read / X-Read</span>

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
                <div class="input-field col s12 m2">
                  <i class="material-icons prefix">store</i>
                  <asp:DropDownList ID="ddlShop" runat="server" CssClass="browser-default"
                    AutoPostBack="true" OnSelectedIndexChanged="ddlShop_SelectedIndexChanged" />
                  <label class="active">Shop</label>
                </div>
                <!-- Register -->
                <div class="input-field col s12 m2">
                  <i class="material-icons prefix">point_of_sale</i>
                  <asp:DropDownList ID="ddlRegister" runat="server" CssClass="browser-default" />
                  <label class="active">Register</label>
                </div>
                <!-- Cashier -->
                <div class="input-field col s12 m2">
                  <i class="material-icons prefix">person</i>
                  <asp:DropDownList ID="ddlCashier" runat="server" CssClass="browser-default" />
                  <label class="active">Cashier</label>
                </div>
              </div>

              <div class="row">
                <!-- Search -->
                <div class="input-field col s12">
                  <i class="material-icons prefix">search</i>
                  <asp:TextBox ID="txtSearch" runat="server" MaxLength="100" />
                  <label for="txtSearch">Search (Shift Id / Register / Cashier)</label>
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
              <div class="notes">Summary groups by Shift. Payments section shows per-method totals for each shift.</div>

            </div>
          </div>
        </div>
      </div>

      <!-- Section A: Shift Summary -->
      <div class="row">
        <div class="col s12">
          <div class="section-title">A) Shift Summary</div>
          <asp:GridView ID="gvShift" runat="server" CssClass="responsive-table highlight"
            AutoGenerateColumns="False" AllowPaging="true" PageSize="25"
            OnPageIndexChanging="gvShift_PageIndexChanging" OnDataBound="gv_DataBound">
            <Columns>
              <asp:BoundField DataField="ShiftId" HeaderText="Shift Id" />
              <asp:BoundField DataField="OpenedAtUtc" HeaderText="Opened (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" HtmlEncode="false" />
              <asp:BoundField DataField="ClosedAtUtc" HeaderText="Closed (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" HtmlEncode="false" />
              <asp:BoundField DataField="ShopName" HeaderText="Shop" />
              <asp:BoundField DataField="RegisterName" HeaderText="Register" />
              <asp:BoundField DataField="CashierName" HeaderText="Cashier" />
              <asp:BoundField DataField="Receipts" HeaderText="Receipts" DataFormatString="{0:N0}" HtmlEncode="false" />
              <asp:BoundField DataField="NetSales" HeaderText="Net Sales" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="TaxTotal" HeaderText="Tax" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="DiscountTotal" HeaderText="Discounts" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="CashAmount" HeaderText="Cash" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="NonCashAmount" HeaderText="Non-Cash" DataFormatString="{0:N2}" HtmlEncode="false" />
                  </Columns>
          </asp:GridView>
        </div>
      </div>

      <!-- Section B: Payments by Method (per shift) -->
      <div class="row">
        <div class="col s12">
          <div class="section-title">B) Payments by Method</div>
          <asp:GridView ID="gvPay" runat="server" CssClass="responsive-table highlight"
            AutoGenerateColumns="False" AllowPaging="true" PageSize="25"
            OnPageIndexChanging="gvPay_PageIndexChanging" OnDataBound="gv_DataBound">
            <Columns>
          
              <asp:BoundField DataField="ShopName" HeaderText="Shop" />
              <asp:BoundField DataField="RegisterName" HeaderText="Register" />
              <asp:BoundField DataField="CashierName" HeaderText="Cashier" />
              <asp:BoundField DataField="PaymentMethod" HeaderText="Payment Method" />
              <asp:BoundField DataField="Amount" HeaderText="Amount" DataFormatString="{0:N2}" HtmlEncode="false" />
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
