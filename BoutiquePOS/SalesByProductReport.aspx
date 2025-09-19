<%@ Page Title="Sales by Product" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="SalesByProductReport.aspx.cs" Inherits="BoutiquePOS.Web.Reports.SalesByProductReport" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

  <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />

  <style>
    /* §7: fix Materialize icon/label overlap */
    .input-field .prefix ~ input,
    .input-field .prefix ~ .select-wrapper input.select-dropdown {
      margin-left: 3rem;
    }
    .input-field .prefix ~ label { left: 3rem; }
    .toolbar .btn, .toolbar .btn-flat { margin-right: 6px; }
    .notes { color: #757575; font-size: 0.9rem; }
  </style>

  <asp:UpdatePanel ID="up1" runat="server" UpdateMode="Conditional">
    <ContentTemplate>

      <!-- Quick help FIRST (on top) -->
      <div class="row">
        <div class="col s12 m7">
          <div class="card">
            <div class="card-content">
              <span class="card-title">
                <i class="material-icons left">help_outline</i>How to use
              </span>
              <ol class="grey-text text-darken-1" style="padding-left:18px">
                <li>Select a <b>Date Range</b> (defaults to last 7 days). You can also pick quick ranges.</li>
                <li>Optionally narrow by <b>Shop</b>, <b>Category</b>, <b>Product</b>, and <b>Cashier</b>.</li>
                <li>Use the search box to filter rows in the grid.</li>
                <li>Click <b>Apply</b> to refresh results; <b>Clear</b> resets filters.</li>
                <li>Use <b>CSV</b> or <b>PDF</b> to export. <b>Print</b> uses the generated PDF with logo and shop details.</li>
              </ol>
              <small class="grey-text">
                Note: Data reflects your selected filters. CSV is raw rows; PDF includes header, logo and totals.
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
              <span class="card-title"><i class="material-icons left">assessment</i>Sales by Product</span>

              <div class="row">
                <!-- Date From -->
                <div class="input-field col s12 m3">
                  <i class="material-icons prefix">event</i>
                  <asp:TextBox ID="txtFrom" runat="server" CssClass="datepicker" />
                  <label for="txtFrom">From (UTC)</label>
                </div>

                <!-- Date To -->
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

                <!-- Category -->
                <div class="input-field col s12 m3">
                  <i class="material-icons prefix">category</i>
                  <asp:DropDownList ID="ddlCategory" runat="server" CssClass="browser-default" />
                  <label class="active">Category</label>
                </div>
              </div>

              <div class="row">
                <!-- Product -->
                <div class="input-field col s12 m6">
                  <i class="material-icons prefix">shopping_cart</i>
                  <asp:DropDownList ID="ddlProduct" runat="server" CssClass="browser-default" />
                  <label class="active">Product</label>
                </div>

                <!-- Cashier -->
                <div class="input-field col s12 m6">
                  <i class="material-icons prefix">person</i>
                  <asp:DropDownList ID="ddlCashier" runat="server" CssClass="browser-default" />
                  <label class="active">Cashier</label>
                </div>
              </div>

              <!-- Toolbar -->
              <div class="row toolbar">
                <div class="col s12">
                  <asp:Button ID="btnApply" runat="server" CssClass="btn waves-effect" Text="Apply"
                    OnClick="btnApply_Click" />
                  <asp:Button ID="btnClear" runat="server" CssClass="btn-flat waves-effect" Text="Clear"
                    OnClick="btnClear_Click" />

                  <asp:Button ID="btnCsv"   runat="server" CssClass="btn waves-effect" Text="CSV"
                    OnClick="btnCsv_Click"   CausesValidation="false" UseSubmitBehavior="true" />
                  <asp:Button ID="btnPdf"   runat="server" CssClass="btn waves-effect" Text="PDF"
                    OnClick="btnPdf_Click"   CausesValidation="false" UseSubmitBehavior="true" />
                  <asp:Button ID="btnPrint" runat="server" CssClass="btn waves-effect" Text="Print"
                    OnClick="btnPrint_Click" CausesValidation="false" UseSubmitBehavior="true" />
                </div>
              </div>

              <asp:ValidationSummary ID="vs" runat="server" CssClass="red-text text-darken-2" DisplayMode="BulletList" />
              <div class="notes">Default date range is last 7 days. Filters narrow the data; exports reflect current filters.</div>

            </div>
          </div>
        </div>
      </div>

      <!-- Grid -->
      <div class="row">
        <div class="col s12">
          <asp:GridView ID="gv" runat="server" CssClass="responsive-table highlight"
            AutoGenerateColumns="False" AllowPaging="true" PageSize="25"
            OnPageIndexChanging="gv_PageIndexChanging" OnDataBound="gv_DataBound">
            <Columns>
              <asp:BoundField DataField="ProductName" HeaderText="Product" />
              <asp:BoundField DataField="VariantSku" HeaderText="Variant" />
              <asp:BoundField DataField="CategoryName" HeaderText="Category" />
              <asp:BoundField DataField="Qty" HeaderText="Qty Sold" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="Subtotal" HeaderText="Subtotal" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="DiscountTotal" HeaderText="Discounts" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="TaxTotal" HeaderText="Tax" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="Total" HeaderText="Total" DataFormatString="{0:N2}" HtmlEncode="false" />
            </Columns>
          </asp:GridView>
        </div>
      </div>

      <!-- §8 re-init after partial postbacks -->
      <script type="text/javascript">
          function initMaterialize() {
              var elems = document.querySelectorAll('select');
              M.FormSelect.init(elems);
              var dateElems = document.querySelectorAll('.datepicker');
              M.Datepicker.init(dateElems, { format: 'yyyy-mm-dd' });
              M.updateTextFields();
          }
          if (typeof (Sys) !== 'undefined' && Sys.WebForms) {
              Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
                  initMaterialize();
              });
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
