<%@ Page Title="Stock Movements" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="StockMovementsReport.aspx.cs" Inherits="BoutiquePOS.Web.Reports.StockMovementsReport" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

  <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />

  <style>
    /* §7: fix Materialize icon/label overlap */
    .input-field .prefix ~ input,
    .input-field .prefix ~ .select-wrapper input.select-dropdown { margin-left: 3rem; }
    .input-field .prefix ~ label { left: 3rem; }
    .toolbar .btn, .toolbar .btn-flat { margin-right: 6px; }
    .notes { color:#757575; font-size:.9rem; }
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
                <li>Pick a <b>Date Range</b> (defaults to last 7 days).</li>
                <li>Filter by <b>Shop</b>, <b>Movement Type</b>, <b>Product</b>, or <b>Variant SKU</b>.</li>
                <li>Click <b>Apply</b> to refresh results; <b>Clear</b> resets filters.</li>
                <li>Use <b>CSV</b>/<b>PDF</b>/<b>Print</b> to export a clean report with logo and totals.</li>
              </ol>
              <small class="grey-text">
                This report lists movements from your stock transaction ledger. Common types: Receive, Sale, Return, Adjustment, Transfer In/Out.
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
              <span class="card-title"><i class="material-icons left">swap_horiz</i>Stock Movements</span>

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
                <!-- Movement Type -->
                <div class="input-field col s12 m3">
                  <i class="material-icons prefix">label</i>
                  <asp:DropDownList ID="ddlType" runat="server" CssClass="browser-default" />
                  <label class="active">Movement Type</label>
                </div>
              </div>

              <div class="row">
                <!-- Product -->
                <div class="input-field col s12 m6">
                  <i class="material-icons prefix">shopping_cart</i>
                  <asp:DropDownList ID="ddlProduct" runat="server" CssClass="browser-default" />
                  <label class="active">Product</label>
                </div>
                <!-- Variant SKU (optional) -->
                <div class="input-field col s12 m6">
                  <i class="material-icons prefix">qr_code_2</i>
                  <asp:TextBox ID="txtSku" runat="server" MaxLength="64" />
                  <label for="txtSku">Variant SKU contains…</label>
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
              <div class="notes">Exports reflect current filters. Totals show the net quantity moved.</div>

            </div>
          </div>
        </div>
      </div>

      <!-- Grid -->
      <div class="row">
        <div class="col s12">
          <asp:GridView ID="gv" runat="server" CssClass="responsive-table highlight"
            AutoGenerateColumns="False" AllowPaging="true" PageSize="50"
            OnPageIndexChanging="gv_PageIndexChanging" OnDataBound="gv_DataBound">
            <Columns>
              <asp:BoundField DataField="CreatedAtUtc" HeaderText="When (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" HtmlEncode="false" />
              <asp:BoundField DataField="ShopName" HeaderText="Shop" />
              <asp:BoundField DataField="TypeName" HeaderText="Type" />
              <asp:BoundField DataField="ProductName" HeaderText="Product" />
              <asp:BoundField DataField="VariantSku" HeaderText="Variant SKU" />
              <asp:BoundField DataField="QtyDelta" HeaderText="Qty Δ" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="UnitCost" HeaderText="Unit Cost" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="Notes" HeaderText="Note/Ref" />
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
