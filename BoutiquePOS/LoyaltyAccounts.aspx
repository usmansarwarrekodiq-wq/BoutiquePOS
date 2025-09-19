<%@ Page Title="Loyalty Accounts" Language="C#" MasterPageFile="~/Site.master"
    AutoEventWireup="true" CodeBehind="LoyaltyAccounts.aspx.cs" Inherits="BoutiquePOS.LoyaltyAccounts" %>

<asp:Content ID="Head" ContentPlaceHolderID="HeadContent" runat="server">
  <style>
    .mt-8{margin-top:8px}.mt-12{margin-top:12px}.mt-16{margin-top:16px}.mt-24{margin-top:24px}
    .val-msg{color:#d32f2f;font-size:.9rem}
    .table-wrap{overflow-x:auto}
    .search-row{display:flex;gap:12px;align-items:center}
    .input-field i.prefix{ top:.75rem }
    .input-field input[type=text], .select-wrapper input.select-dropdown { margin-left:3rem }
    .input-field label{ left:3rem }
    .note{font-size:.9rem;color:#616161}
     .input-field i.prefix { top: .6rem; } /* small tweak so icons sit nicely */
  .input-field .prefix + input,
  .input-field .prefix + textarea,
  .input-field .prefix ~ .select-wrapper input.select-dropdown {
      margin-left: 3rem !important;
      width: calc(100% - 3rem) !important;
  }
  .input-field label { left: 3rem !important; }

  /* When we purposely use browser-default on <select>, give it the same left margin */
  .ml-icon { margin-left: 3rem !important; display: block; }
  .label-fixed { left: 3rem !important; } /* use on labels that must stay visible (e.g., for selects) */

  /* Grid/search prefix alignment */
  .search-row .input-field i.prefix { top: .5rem; }

  /* Prevent overlap on small screens */
  @media (max-width: 600px) {
    .input-field i.prefix { top: .4rem; }
  }
  </style>
</asp:Content>

<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
  <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />
  <asp:UpdatePanel ID="upMain" runat="server" UpdateMode="Conditional">
    <ContentTemplate>

      <asp:ValidationSummary ID="vs" runat="server" CssClass="val-msg mt-12" />

      <!-- TIPS / HOW-TO -->
      <div class="card blue lighten-5">
        <div class="card-content">
          <span class="card-title"><i class="material-icons left">info</i> Tips &amp; How to Use</span>
          <ul class="browser-default">
            <li><b>Customer</b> is required. Use the dropdown to pick an existing customer.</li>
            <li><b>Shop</b> is optional. Leave blank to create a <i>global</i> account (applies across shops).</li>
            <li><b>Tier</b> is optional. When you choose a Shop, the Tier list filters to that shop and global tiers.</li>
            <li><b>PointsBalance</b> is numeric; use positive values to seed points (imports/migrations).</li>
            <li>Use <b>New</b> to clear, <b>Save</b> to insert/update, <b>Delete</b> to remove. Search the grid by customer, shop, or tier.</li>
          </ul>
        </div>
      </div>

      <!-- FORM -->
      <div class="card">
        <div class="card-content">
          <span class="card-title">Loyalty Account</span>
          <p class="note">Matches dbo.LoyaltyAccount columns (CustomerId, ShopId [optional], PointsBalance, TierId [optional]).</p>

          <asp:HiddenField ID="hfId" runat="server" />

          <div class="row">
            <!-- CustomerId -->
            <div class="input-field col s12 m6">
              <i class="material-icons prefix">person</i>
              <asp:DropDownList ID="ddlCustomer" runat="server" CssClass="browser-default ml-icon" />
              <label class="active" for="ddlCustomer">Customer</label>
              <asp:RequiredFieldValidator ID="rfvCustomer" runat="server"
                ControlToValidate="ddlCustomer" InitialValue=""
                CssClass="val-msg" ErrorMessage="Customer is required." />
            </div>

            <!-- ShopId (nullable) -->
            <div class="input-field col s12 m6">
              <i class="material-icons prefix">store</i>
              <asp:DropDownList ID="ddlShop" runat="server" CssClass="browser-default ml-icon"
                 AutoPostBack="true" OnSelectedIndexChanged="ddlShop_SelectedIndexChanged" />
              <label class="active" for="ddlShop">Shop (optional)</label>
            </div>

            <!-- TierId (nullable, filtered by Shop) -->
            <div class="input-field col s12 m6">
              <i class="material-icons prefix">loyalty</i>
              <asp:DropDownList ID="ddlTier" runat="server" CssClass="browser-default ml-icon" />
              <label class="active" for="ddlTier">Tier (optional)</label>
            </div>

            <!-- PointsBalance -->
            <div class="input-field col s12 m6">
              <i class="material-icons prefix">grade</i>
              <asp:TextBox ID="txtPoints" runat="server" CssClass="validate" />
              <label for="txtPoints">PointsBalance</label>
              <asp:RequiredFieldValidator ID="rfvPoints" runat="server"
                ControlToValidate="txtPoints" CssClass="val-msg" ErrorMessage="PointsBalance is required." />
              <asp:RegularExpressionValidator ID="revPoints" runat="server"
                ControlToValidate="txtPoints" CssClass="val-msg"
                ValidationExpression="^\d+(\.\d{1,4})?$"
                ErrorMessage="Enter a number (up to 4 decimals)." />
            </div>
          </div>

          <div class="mt-12">
            <asp:Button ID="btnNew" runat="server" CssClass="btn grey lighten-1 black-text waves-effect"
              Text="New" OnClick="btnNew_Click" CausesValidation="false" />
            <asp:Button ID="btnSave" runat="server" CssClass="btn waves-effect"
              Text="Save" OnClick="btnSave_Click" />
            <asp:Button ID="btnDelete" runat="server" CssClass="btn red waves-effect"
              Text="Delete" OnClick="btnDelete_Click" CausesValidation="false" />
            <asp:Label ID="lblMsg" runat="server" CssClass="val-msg mt-12" />
          </div>
        </div>
      </div>

      <!-- GRID -->
      <div class="card mt-16">
        <div class="card-content">
          <span class="card-title">Loyalty Accounts</span>

          <div class="search-row">
            <div class="input-field" style="flex:1">
              <i class="material-icons prefix">search</i>
              <asp:TextBox ID="txtSearch" runat="server" />
              <label for="txtSearch">Search (customer, shop, tier)</label>
            </div>
            <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn"
              OnClick="btnSearch_Click" CausesValidation="false" />
          </div>

          <div class="table-wrap mt-16">
            <asp:GridView ID="gv" runat="server" CssClass="responsive-table highlight"
              AutoGenerateColumns="False" AllowPaging="true" PageSize="10"
              OnPageIndexChanging="gv_PageIndexChanging"
              OnSelectedIndexChanged="gv_SelectedIndexChanged"
              DataKeyNames="LoyaltyAccountId">
              <Columns>
                <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                <asp:BoundField DataField="LoyaltyAccountId" HeaderText="ID" />
                <asp:BoundField DataField="CustomerName" HeaderText="Customer" />
                <asp:BoundField DataField="ShopName" HeaderText="Shop" />
                <asp:BoundField DataField="TierName" HeaderText="Tier" />
                <asp:BoundField DataField="PointsBalance" HeaderText="Points" />
              </Columns>
            </asp:GridView>
          </div>
        </div>
      </div>

    </ContentTemplate>
    <Triggers>
      <asp:AsyncPostBackTrigger ControlID="btnSave" EventName="Click" />
      <asp:AsyncPostBackTrigger ControlID="btnSearch" EventName="Click" />
      <asp:AsyncPostBackTrigger ControlID="ddlShop" EventName="SelectedIndexChanged" />
    </Triggers>
  </asp:UpdatePanel>

  <!-- Materialize re-init after async postbacks -->
  <script type="text/javascript">
    (function(){
      function initMaterialize(){
        try{
          if(window.M && M.updateTextFields){ M.updateTextFields(); }
          var elems = document.querySelectorAll('select');
          if (M.FormSelect) { M.FormSelect.init(elems); }
        }catch(_){}
      }
      if(typeof(Sys)!=='undefined' && Sys.WebForms && Sys.WebForms.PageRequestManager){
        Sys.WebForms.PageRequestManager.getInstance().add_endRequest(initMaterialize);
      }
      document.addEventListener('DOMContentLoaded', initMaterialize);
    })();
  </script>
</asp:Content>
