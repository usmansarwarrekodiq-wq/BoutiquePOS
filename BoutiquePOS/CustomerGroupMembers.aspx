<%@ Page Title="Customer Group Members" Language="C#" MasterPageFile="~/Site.master"
    AutoEventWireup="true" CodeBehind="CustomerGroupMembers.aspx.cs" Inherits="BoutiquePOS.CustomerGroupMembers" %>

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
            <li>Select a <b>Group</b> to view its members.</li>
            <li>Pick a <b>Customer</b> to add to the selected group, then click <b>Add Member</b>.</li>
            <li>To remove, select a row in the grid (or pick the same customer) and click <b>Remove Member</b>.</li>
            <li>Use the <b>Search</b> box to filter members by name or email.</li>
            <li>No extra fields are stored here: membership is a simple link between <i>Customer</i> and <i>CustomerGroup</i>.</li>
          </ul>
        </div>
      </div>

      <!-- FORM -->
      <div class="card">
        <div class="card-content">
          <span class="card-title">Customer Group Members</span>
          <p class="note">Matches dbo.CustomerGroupMember (CustomerId, CustomerGroupId). Composite PK; duplicates are blocked by the database.</p>

          <asp:HiddenField ID="hfSelectedCustomerId" runat="server" />

          <div class="row">
            <!-- Group -->
            <div class="input-field col s12 m6">
              <i class="material-icons prefix">group_work</i>
              <asp:DropDownList ID="ddlGroup" runat="server" CssClass="browser-default"
                AutoPostBack="true" OnSelectedIndexChanged="ddlGroup_SelectedIndexChanged" />
              <label class="active" for="ddlGroup">Group</label>
              <asp:RequiredFieldValidator ID="rfvGroup" runat="server"
                ControlToValidate="ddlGroup" InitialValue=""
                CssClass="val-msg" ErrorMessage="Group is required." />
            </div>

            <!-- Customer -->
            <div class="input-field col s12 m6">
              <i class="material-icons prefix">person</i>
              <asp:DropDownList ID="ddlCustomer" runat="server" CssClass="browser-default" />
              <label class="active" for="ddlCustomer">Customer</label>
              <asp:RequiredFieldValidator ID="rfvCustomer" runat="server"
                ControlToValidate="ddlCustomer" InitialValue=""
                CssClass="val-msg" ErrorMessage="Customer is required." />
            </div>
          </div>

          <div class="mt-12">
            <asp:Button ID="btnAdd" runat="server" CssClass="btn waves-effect"
              Text="Add Member" OnClick="btnAdd_Click" />
            <asp:Button ID="btnRemove" runat="server" CssClass="btn red waves-effect"
              Text="Remove Member" OnClick="btnRemove_Click" CausesValidation="false" />
            <asp:Label ID="lblMsg" runat="server" CssClass="val-msg mt-12" />
          </div>
        </div>
      </div>

      <!-- GRID -->
      <div class="card mt-16">
        <div class="card-content">
          <span class="card-title">Members of Selected Group</span>

          <div class="search-row">
            <div class="input-field" style="flex:1">
              <i class="material-icons prefix">search</i>
              <asp:TextBox ID="txtSearch" runat="server" />
              <label for="txtSearch">Search (name or email)</label>
            </div>
            <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn"
              OnClick="btnSearch_Click" CausesValidation="false" />
          </div>

          <div class="table-wrap mt-16">
            <asp:GridView ID="gv" runat="server" CssClass="responsive-table highlight"
              AutoGenerateColumns="False" AllowPaging="true" PageSize="10"
              OnPageIndexChanging="gv_PageIndexChanging"
              OnSelectedIndexChanged="gv_SelectedIndexChanged"
              DataKeyNames="CustomerId">
              <Columns>
                <asp:CommandField ShowSelectButton="true" SelectText="Select" />
                <asp:BoundField DataField="CustomerId" HeaderText="Customer ID" />
                <asp:BoundField DataField="CustomerName" HeaderText="Name" />
                <asp:BoundField DataField="Email" HeaderText="Email" />
                <asp:BoundField DataField="Phone" HeaderText="Phone" />
              </Columns>
            </asp:GridView>
          </div>
        </div>
      </div>

    </ContentTemplate>
    <Triggers>
      <asp:AsyncPostBackTrigger ControlID="btnAdd" EventName="Click" />
      <asp:AsyncPostBackTrigger ControlID="btnRemove" EventName="Click" />
      <asp:AsyncPostBackTrigger ControlID="btnSearch" EventName="Click" />
      <asp:AsyncPostBackTrigger ControlID="ddlGroup" EventName="SelectedIndexChanged" />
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
