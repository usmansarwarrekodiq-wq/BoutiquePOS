<%@ Page Title="Loyalty Transactions" Language="C#" MasterPageFile="~/Site.master"
    AutoEventWireup="true" CodeBehind="LoyaltyTxns.aspx.cs" Inherits="BoutiquePOS.LoyaltyTxns" %>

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
            <li>Select a <b>Customer</b> and (optionally) a <b>Shop</b> to filter loyalty accounts (global accounts appear when Shop is blank).</li>
            <li>Pick the <b>Loyalty Account</b> (Customer + Shop/global). If none exists, create it from <i>Loyalty Accounts</i> first.</li>
            <li>Enter <b>Points</b> (a positive number) and a <b>Reason</b>, then click <b>Add Points</b> or <b>Redeem Points</b>.</li>
            <li><b>RefTable/RefId</b> are optional references (e.g., Sale/123) to link the transaction back to another record.</li>
            <li>The grid shows recent transactions; select a row to view details. <b>Delete</b> reverses the balance impact safely.</li>
          </ul>
        </div>
      </div>

      <!-- FORM -->
      <div class="card">
        <div class="card-content">
          <span class="card-title">Loyalty Transaction</span>
          <p class="note">Matches dbo.LoyaltyTxn (Account, PointsDelta, Reason, RefTable/RefId). Inserts use spLoyalty_Add / spLoyalty_Redeem.</p>

          <asp:HiddenField ID="hfTxnId" runat="server" />
          <asp:HiddenField ID="hfAccountId" runat="server" />

          <div class="row">
            <!-- Customer -->
            <div class="input-field col s12 m4">
              <i class="material-icons prefix">person</i>
              <asp:DropDownList ID="ddlCustomer" runat="server" CssClass="browser-default"
                  AutoPostBack="true" OnSelectedIndexChanged="ddlCustomer_SelectedIndexChanged" />
              <label class="active" for="ddlCustomer">Customer</label>
              <asp:RequiredFieldValidator ID="rfvCustomer" runat="server"
                ControlToValidate="ddlCustomer" InitialValue=""
                CssClass="val-msg" ErrorMessage="Customer is required." />
            </div>

            <!-- Shop (nullable) -->
            <div class="input-field col s12 m4">
              <i class="material-icons prefix">store</i>
              <asp:DropDownList ID="ddlShop" runat="server" CssClass="browser-default"
                  AutoPostBack="true" OnSelectedIndexChanged="ddlShop_SelectedIndexChanged" />
              <label class="active" for="ddlShop">Shop (optional)</label>
            </div>

            <!-- Loyalty Account (based on Customer + Shop/global) -->
            <div class="input-field col s12 m4">
              <i class="material-icons prefix">grade</i>
              <asp:DropDownList ID="ddlAccount" runat="server" CssClass="browser-default" />
              <label class="active" for="ddlAccount">Loyalty Account</label>
              <asp:RequiredFieldValidator ID="rfvAccount" runat="server"
                ControlToValidate="ddlAccount" InitialValue=""
                CssClass="val-msg" ErrorMessage="Loyalty Account is required." />
            </div>

            <!-- Points (positive number) -->
            <div class="input-field col s12 m4">
              <i class="material-icons prefix">stars</i>
              <asp:TextBox ID="txtPoints" runat="server" CssClass="validate" />
              <label for="txtPoints">Points</label>
              <asp:RequiredFieldValidator ID="rfvPoints" runat="server"
                ControlToValidate="txtPoints" CssClass="val-msg" ErrorMessage="Points are required." />
              <asp:RegularExpressionValidator ID="revPoints" runat="server"
                ControlToValidate="txtPoints" CssClass="val-msg"
                ValidationExpression="^\d+(\.\d{1,4})?$"
                ErrorMessage="Enter a positive number (up to 4 decimals)." />
            </div>

            <!-- Reason -->
            <div class="input-field col s12 m8">
              <i class="material-icons prefix">notes</i>
              <asp:TextBox ID="txtReason" runat="server" CssClass="validate" MaxLength="120" />
              <label for="txtReason">Reason</label>
              <asp:RequiredFieldValidator ID="rfvReason" runat="server"
                ControlToValidate="txtReason" CssClass="val-msg" ErrorMessage="Reason is required." />
            </div>

            <!-- RefTable / RefId (optional) -->
            <div class="input-field col s12 m4">
              <i class="material-icons prefix">link</i>
              <asp:TextBox ID="txtRefTable" runat="server" CssClass="validate" MaxLength="50" />
              <label for="txtRefTable">RefTable (optional)</label>
            </div>
            <div class="input-field col s12 m4">
              <i class="material-icons prefix">fingerprint</i>
              <asp:TextBox ID="txtRefId" runat="server" CssClass="validate" />
              <label for="txtRefId">RefId (optional)</label>
              <asp:RegularExpressionValidator ID="revRefId" runat="server"
                ControlToValidate="txtRefId" CssClass="val-msg"
                ValidationExpression="^\d*$" ErrorMessage="RefId must be an integer." />
            </div>
          </div>

          <div class="mt-12">
            <asp:Button ID="btnNew" runat="server" CssClass="btn grey lighten-1 black-text waves-effect"
              Text="New" OnClick="btnNew_Click" CausesValidation="false" />
            <asp:Button ID="btnAdd" runat="server" CssClass="btn waves-effect"
              Text="Add Points" OnClick="btnAdd_Click" />
            <asp:Button ID="btnRedeem" runat="server" CssClass="btn orange waves-effect"
              Text="Redeem Points" OnClick="btnRedeem_Click" />
            <asp:Button ID="btnDelete" runat="server" CssClass="btn red waves-effect"
              Text="Delete Txn" OnClick="btnDelete_Click" CausesValidation="false" />
            <asp:Label ID="lblMsg" runat="server" CssClass="val-msg mt-12" />
          </div>
        </div>
      </div>

      <!-- GRID -->
      <div class="card mt-16">
        <div class="card-content">
          <span class="card-title">Loyalty Transactions</span>

          <div class="search-row">
            <div class="input-field" style="flex:1">
              <i class="material-icons prefix">search</i>
              <asp:TextBox ID="txtSearch" runat="server" />
              <label for="txtSearch">Search (customer, shop, reason)</label>
            </div>
            <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn"
              OnClick="btnSearch_Click" CausesValidation="false" />
          </div>

          <div class="table-wrap mt-16">
            <asp:GridView ID="gv" runat="server" CssClass="responsive-table highlight"
              AutoGenerateColumns="False" AllowPaging="true" PageSize="10"
              OnPageIndexChanging="gv_PageIndexChanging"
              OnSelectedIndexChanged="gv_SelectedIndexChanged"
              DataKeyNames="LoyaltyTxnId">
              <Columns>
                <asp:CommandField ShowSelectButton="true" SelectText="View" />
                <asp:BoundField DataField="LoyaltyTxnId" HeaderText="ID" />
                <asp:BoundField DataField="CustomerName" HeaderText="Customer" />
                <asp:BoundField DataField="ShopName" HeaderText="Shop" />
                <asp:BoundField DataField="PointsDelta" HeaderText="PointsΔ" />
                <asp:BoundField DataField="Reason" HeaderText="Reason" />
                <asp:BoundField DataField="CreatedAtUtc" HeaderText="UTC Time" />
                <asp:BoundField DataField="RefTable" HeaderText="RefTable" />
                <asp:BoundField DataField="RefId" HeaderText="RefId" />
              </Columns>
            </asp:GridView>
          </div>
        </div>
      </div>

    </ContentTemplate>
    <Triggers>
      <asp:AsyncPostBackTrigger ControlID="btnAdd" EventName="Click" />
      <asp:AsyncPostBackTrigger ControlID="btnRedeem" EventName="Click" />
      <asp:AsyncPostBackTrigger ControlID="btnDelete" EventName="Click" />
      <asp:AsyncPostBackTrigger ControlID="btnSearch" EventName="Click" />
      <asp:AsyncPostBackTrigger ControlID="ddlCustomer" EventName="SelectedIndexChanged" />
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
