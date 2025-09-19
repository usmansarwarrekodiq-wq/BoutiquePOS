<%@ Page Title="Sales Summary" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="SalesSummaryReport.aspx.cs" Inherits="BoutiquePOS.Web.Reports.SalesSummaryReport" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

  <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />

  <style>
    /* §7: fix Materialize icon/label overlap */
    .input-field .prefix ~ input,
    .input-field .prefix ~ .select-wrapper input.select-dropdown {
      margin-left: 3rem;
    }
    .input-field .prefix ~ label {
      left: 3rem;
    }
    .toolbar .btn, .toolbar .btn-flat { margin-right: 6px; }
    .totals-card .card-content .row { margin-bottom: 6px; }
    .notes { color: #757575; font-size: 0.9rem; }
  </style>

  <asp:UpdatePanel ID="up1" runat="server" UpdateMode="Conditional">
    <ContentTemplate>
         <!-- Quick help (§6) -->
 <!-- Quick help -->
 <div class="row">
   <div class="col s12 m7">
     <div class="card">
       <div class="card-content">
         <span class="card-title">
           <i class="material-icons left">help_outline</i>How to use
         </span>
         <ol class="grey-text text-darken-1" style="padding-left:18px">
           <li>Select a <b>Date Range</b> (defaults to last 7 days). You can also pick quick ranges.</li>
           <li>Optionally narrow by <b>Shop</b>, <b>Register</b>, <b>Cashier</b>, and other filters.</li>
           <li>Use the search box to filter rows in the grid.</li>
           <li>Click <b>Apply</b> to refresh results; <b>Clear</b> resets filters.</li>
           <li>Use <b>CSV</b> or <b>PDF</b> to export. <b>Print</b> uses the generated PDF with logo and shop details.</li>
         </ol>
         <small class="grey-text">
           Note: Data reflects your selected filters. Some exports include summary totals; FK-related deletions are blocked by constraints.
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
              <span class="card-title"><i class="material-icons left">assessment</i>Sales Summary</span>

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
                  <asp:DropDownList ID="ddlShop" runat="server" CssClass="browser-default" AutoPostBack="true" OnSelectedIndexChanged="ddlShop_SelectedIndexChanged" />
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

                <!-- Status -->
                <div class="input-field col s12 m3">
                  <i class="material-icons prefix">flag</i>
                  <asp:DropDownList ID="ddlStatus" runat="server" CssClass="browser-default">
                    <asp:ListItem Text="(Any)" Value="" />
                    <asp:ListItem Text="COMPLETED" Value="COMPLETED" />
                    <asp:ListItem Text="DRAFT" Value="DRAFT" />
                    <asp:ListItem Text="VOID" Value="VOID" />
                  </asp:DropDownList>
                  <label class="active">Status</label>
                </div>

                <!-- Search box -->
                <div class="input-field col s12 m6">
                  <i class="material-icons prefix">search</i>
                  <asp:TextBox ID="txtSearch" runat="server" MaxLength="80" />
                  <label for="txtSearch">Search (DocNo, Shop, Register, Cashier)</label>
                </div>
              </div>

              <!-- Toolbar -->
              <div class="row toolbar">
                <div class="col s12">
                  <asp:Button ID="btnApply" runat="server" CssClass="btn waves-effect" Text="Apply" OnClick="btnApply_Click" />
                  <asp:Button ID="btnClear" runat="server" CssClass="btn-flat waves-effect" Text="Clear" OnClick="btnClear_Click" />
                  <asp:Button ID="btnCsv" runat="server" CssClass="btn waves-effect" Text="CSV" OnClick="btnCsv_Click" />
                  <asp:Button ID="btnPdf" runat="server" CssClass="btn waves-effect" Text="PDF" OnClick="btnPdf_Click" />
                  <asp:Button ID="btnPrint" runat="server" CssClass="btn waves-effect" Text="Print" OnClick="btnPrint_Click" />
                </div>
              </div>

              <asp:ValidationSummary ID="vs" runat="server" CssClass="red-text text-darken-2" DisplayMode="BulletList" />
              <div class="notes">Default date range is last 7 days. Filters narrow the data; CSV is raw rows, PDF includes header, logo and totals.</div>

            </div>
          </div>
        </div>
      </div>

      <!-- Totals -->
      <div class="row">
        <div class="col s12 m6">
          <div class="card totals-card">
            <div class="card-content">
              <span class="card-title"><i class="material-icons left">functions</i>Totals</span>
              <div class="row"><div class="col s6">Subtotal</div><div class="col s6 right-align"><asp:Label ID="lblSubtotal" runat="server" /></div></div>
              <div class="row"><div class="col s6">Discounts</div><div class="col s6 right-align"><asp:Label ID="lblDiscounts" runat="server" /></div></div>
              <div class="row"><div class="col s6">Tax</div><div class="col s6 right-align"><asp:Label ID="lblTax" runat="server" /></div></div>
              <div class="row"><div class="col s6">Total</div><div class="col s6 right-align"><asp:Label ID="lblTotal" runat="server" /></div></div>
              <div class="row"><div class="col s6">Amount Paid</div><div class="col s6 right-align"><asp:Label ID="lblPaid" runat="server" /></div></div>
              <div class="row"><div class="col s6">Balance Due</div><div class="col s6 right-align"><asp:Label ID="lblDue" runat="server" /></div></div>
            </div>
          </div>
        </div>
      </div>

      <!-- Grid -->
      <div class="row">
        <div class="col s12">
          <asp:GridView ID="gv" runat="server" CssClass="responsive-table highlight" AutoGenerateColumns="False" AllowPaging="true" PageSize="25"
            OnPageIndexChanging="gv_PageIndexChanging" OnDataBound="gv_DataBound">
            <Columns>
              <asp:BoundField DataField="CreatedAtUtc" HeaderText="Created (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" />
              <asp:BoundField DataField="CompletedAtUtc" HeaderText="Completed (UTC)" DataFormatString="{0:yyyy-MM-dd HH:mm}" />
              <asp:BoundField DataField="DocNo" HeaderText="Doc No" />
              <asp:BoundField DataField="Type" HeaderText="Type" />
              <asp:BoundField DataField="Status" HeaderText="Status" />
              <asp:BoundField DataField="ShopName" HeaderText="Shop" />
              <asp:BoundField DataField="RegisterName" HeaderText="Register" />
              <asp:BoundField DataField="CashierName" HeaderText="Cashier" />
              <asp:BoundField DataField="Subtotal" HeaderText="Subtotal" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="DiscountTotal" HeaderText="Discounts" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="TaxTotal" HeaderText="Tax" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="Total" HeaderText="Total" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="AmountPaid" HeaderText="Paid" DataFormatString="{0:N2}" HtmlEncode="false" />
              <asp:BoundField DataField="BalanceDue" HeaderText="Balance" DataFormatString="{0:N2}" HtmlEncode="false" />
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
