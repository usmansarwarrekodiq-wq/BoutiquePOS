<%@ Page Title="Returns Analysis" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="ReturnsAnalysisReport.aspx.cs" Inherits="BoutiquePOS.Web.Reports.ReturnsAnalysisReport" %>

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

      <!-- Quick help FIRST (on top) -->
      <div class="row">
        <div class="col s12 m7">
          <div class="card">
            <div class="card-content">
              <span class="card-title"><i class="material-icons left">help_outline</i>How to use</span>
              <ol class="grey-text text-darken-1" style="padding-left:18px">
                <li>Select a <b>Date Range</b> (defaults to last 7 days).</li>
                <li>Optionally filter by <b>Shop</b>, <b>Customer</b> (for customer returns), and <b>Supplier</b> (for supplier returns).</li>
                <li>Use the search box for return number / notes.</li>
                <li>Click <b>Apply</b> to refresh; <b>Clear</b> resets filters.</li>
                <li><b>CSV</b>/<b>PDF</b>/<b>Print</b> export both sections with totals and branding.</li>
              </ol>
              <small class="grey-text">
                Customer returns reflect refunds/credits; supplier returns reflect goods sent back to suppliers.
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
              <span class="card-title"><i class="material-icons left">undo</i>Returns Analysis</span>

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
                <!-- Customer -->
                <div class="input-field col s12 m2">
                  <i class="material-icons prefix">person</i>
                  <asp:DropDownList ID="ddlCustomer" runat="server" CssClass="browser-default" />
                  <label class="active">Customer</label>
                </div>
                <!-- Supplier -->
                <div class="input-field col s12 m2">
                  <i class="material-icons prefix">handshake</i>
                  <asp:DropDownList ID="ddlSupplier" runat="server" CssClass="browser-default" />
                  <label class="active">Supplier</label>
                </div>
              </div>

              <div class="row">
                <!-- Search -->
                <div class="input-field col s12">
                  <i class="material-icons prefix">search</i>
                  <asp:TextBox ID="txtSearch" runat="server" MaxLength="100" />
                  <label for="txtSearch">Search (Return # / Notes)</label>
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
              <div class="notes">Both sections respect your selected date range and filters; totals appear in exports.</div>

            </div>
          </div>
        </div>
      </div>

      <!-- Section A: Customer Returns -->
      <div class="row">
        <div class="col s12">
          <div class="section-title">A) Customer Returns</div>
          <asp:GridView ID="gvCust" runat="server" CssClass="responsive-table highlight"
            AutoGenerateColumns="False" AllowPaging="true" PageSize="25"
            OnPageIndexChanging="gvCust_PageIndexChanging" OnDataBound="gv_DataBound">
            <Columns>
              <asp:BoundField DataField="CreatedAtUtc" HeaderText="When (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" HtmlEncode="false" />
              <asp:BoundField DataField="ReturnNumber" HeaderText="Return #" />
              <asp:BoundField DataField="ShopName" HeaderText="Shop" />
              <asp:BoundField DataField="CustomerName" HeaderText="Customer" />
              <asp:BoundField DataField="TotalAmount" HeaderText="Amount" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="Note" HeaderText="Note" />
            </Columns>
          </asp:GridView>
        </div>
      </div>

      <!-- Section B: Supplier Returns -->
      <div class="row">
        <div class="col s12">
          <div class="section-title">B) Supplier Returns</div>
          <asp:GridView ID="gvSupp" runat="server" CssClass="responsive-table highlight"
            AutoGenerateColumns="False" AllowPaging="true" PageSize="25"
            OnPageIndexChanging="gvSupp_PageIndexChanging" OnDataBound="gv_DataBound">
            <Columns>
              <asp:BoundField DataField="CreatedAtUtc" HeaderText="When (UTC)" DataFormatString="{0:yyyy-MM-dd}" HtmlEncode="false" />
              <asp:BoundField DataField="ReturnNumber" HeaderText="Return #" />
              <asp:BoundField DataField="ShopName" HeaderText="Shop" />
              <asp:BoundField DataField="SupplierName" HeaderText="Supplier" />
              <asp:BoundField DataField="TotalAmount" HeaderText="Amount" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="Note" HeaderText="Note" />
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
