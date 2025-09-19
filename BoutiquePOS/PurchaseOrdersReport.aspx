<%@ Page Title="Purchase Orders" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="PurchaseOrdersReport.aspx.cs" Inherits="BoutiquePOS.Web.Reports.PurchaseOrdersReport" %>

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
                <li>Select a <b>Date Range</b> for PO creation (defaults to last 7 days).</li>
                <li>Filter by <b>Shop</b>, <b>Supplier</b>, and <b>Status</b> (Open / Received).</li>
                <li>Use the search box for PO number or notes.</li>
                <li>Click <b>Apply</b> to refresh; <b>Clear</b> resets filters.</li>
                <li><b>CSV</b>/<b>PDF</b>/<b>Print</b> export both sections: (A) Orders list, (B) Supplier performance.</li>
              </ol>
              <small class="grey-text">
                On-time % compares <b>ExpectedAtUtc</b> vs <b>ReceivedAtUtc</b>. Avg lead-time = days between CreatedAtUtc and ReceivedAtUtc.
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
              <span class="card-title"><i class="material-icons left">local_shipping</i>Purchase Orders</span>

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
                <!-- Supplier -->
                <div class="input-field col s12 m3">
                  <i class="material-icons prefix">handshake</i>
                  <asp:DropDownList ID="ddlSupplier" runat="server" CssClass="browser-default" />
                  <label class="active">Supplier</label>
                </div>
              </div>

              <div class="row">
                <!-- Status -->
                <div class="input-field col s12 m3">
                  <i class="material-icons prefix">flag</i>
                  <asp:DropDownList ID="ddlStatus" runat="server" CssClass="browser-default" />
                  <label class="active">Status</label>
                </div>
                <!-- Search -->
                <div class="input-field col s12 m9">
                  <i class="material-icons prefix">search</i>
                  <asp:TextBox ID="txtSearch" runat="server" MaxLength="100" />
                  <label for="txtSearch">Search (PO # / Notes)</label>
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
              <div class="notes">Exports reflect current filters. Defaults to last 7 days for PO creation date.</div>

            </div>
          </div>
        </div>
      </div>

      <!-- Section A: Orders list -->
      <div class="row">
        <div class="col s12">
          <div class="section-title">A) Orders</div>
          <asp:GridView ID="gvOrders" runat="server" CssClass="responsive-table highlight"
            AutoGenerateColumns="False" AllowPaging="true" PageSize="25"
            OnPageIndexChanging="gvOrders_PageIndexChanging" OnDataBound="gv_DataBound">
            <Columns>
              <asp:BoundField DataField="PONumber" HeaderText="PO #" />
              <asp:BoundField DataField="CreatedAtUtc" HeaderText="Created (UTC)" DataFormatString="{0:yyyy-MM-dd}" HtmlEncode="false" />
              <asp:BoundField DataField="ShopName" HeaderText="Shop" />
              <asp:BoundField DataField="SupplierName" HeaderText="Supplier" />
              <asp:BoundField DataField="Status" HeaderText="Status" />
              <asp:BoundField DataField="ExpectedAtUtc" HeaderText="Expected (UTC)" DataFormatString="{0:yyyy-MM-dd}" HtmlEncode="false" />
              <asp:BoundField DataField="ReceivedAtUtc" HeaderText="Received (UTC)" DataFormatString="{0:yyyy-MM-dd}" HtmlEncode="false" />
              <asp:BoundField DataField="Lines" HeaderText="Lines" DataFormatString="{0:N0}" HtmlEncode="false" />
              <asp:BoundField DataField="QtyOrdered" HeaderText="Qty Ordered" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="QtyReceived" HeaderText="Qty Received" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="TotalCost" HeaderText="Total Cost" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="Note" HeaderText="Note" />
            </Columns>
          </asp:GridView>
        </div>
      </div>

      <!-- Section B: Supplier performance -->
      <div class="row">
        <div class="col s12">
          <div class="section-title">B) Supplier Performance</div>
          <asp:GridView ID="gvSupPerf" runat="server" CssClass="responsive-table highlight"
            AutoGenerateColumns="False" AllowPaging="true" PageSize="25"
            OnPageIndexChanging="gvSupPerf_PageIndexChanging" OnDataBound="gv_DataBound">
            <Columns>
              <asp:BoundField DataField="SupplierName" HeaderText="Supplier" />
              <asp:BoundField DataField="Orders" HeaderText="Orders" DataFormatString="{0:N0}" HtmlEncode="false" />
              <asp:BoundField DataField="Received" HeaderText="Received" DataFormatString="{0:N0}" HtmlEncode="false" />
              <asp:BoundField DataField="OnTime" HeaderText="On-Time" DataFormatString="{0:N0}" HtmlEncode="false" />
              <asp:BoundField DataField="OnTimePct" HeaderText="On-Time %" DataFormatString="{0:P2}" HtmlEncode="false" />
              <asp:BoundField DataField="AvgLeadDays" HeaderText="Avg Lead (days)" DataFormatString="{0:N1}" HtmlEncode="false" />
              <asp:BoundField DataField="TotalCost" HeaderText="Cost Total" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="QtyOrdered" HeaderText="Qty Ordered" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="QtyReceived" HeaderText="Qty Received" DataFormatString="{0:N2}" HtmlEncode="false" />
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

    <!-- force full postback for file downloads -->
    <Triggers>
      <asp:PostBackTrigger ControlID="btnCsv" />
      <asp:PostBackTrigger ControlID="btnPdf" />
      <asp:PostBackTrigger ControlID="btnPrint" />
    </Triggers>
  </asp:UpdatePanel>
</asp:Content>
