<%@ Page Title="Categories" Language="C#" MasterPageFile="~/Site.master"
    AutoEventWireup="true" CodeBehind="Categories.aspx.cs" Inherits="BoutiquePOS.Categories" %>

<asp:Content ID="Head" ContentPlaceHolderID="HeadContent" runat="server">
  <style>
    .mt-8{margin-top:8px}.mt-12{margin-top:12px}.mt-16{margin-top:16px}.mt-24{margin-top:24px}
    .val-msg{color:#d32f2f;font-size:.9rem}
    .table-wrap{overflow-x:auto}
    .search-row{display:flex;gap:12px;align-items:center}
    .input-field i.prefix{ top:.75rem }
    .input-field input[type=text], .select-wrapper input.select-dropdown { margin-left:3rem }
    .input-field label{ left:3rem }
    .switch label .lever{margin:0 10px}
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
            <li><b>Name</b> is required. <b>Code</b> is optional.</li>
            <li><b>Parent</b> sets hierarchy (leave as <i>Root</i> for a top-level category).</li>
            <li><b>IsActive</b> controls whether staff can assign products to this category.</li>
            <li>The pair <b>(ParentId, Name)</b> must be unique. If you see a duplicate error, rename or change the parent.</li>
            <li>Use <b>New</b> to clear, <b>Save</b> to insert/update, <b>Delete</b> to remove. Deletion fails if subcategories or products reference it.</li>
          </ul>
        </div>
      </div>

      <!-- FORM -->
      <div class="card">
        <div class="card-content">
          <span class="card-title">Category</span>
          <p class="note">Matches dbo.Category: ParentId (nullable), Name, Code (nullable), IsActive.</p>

          <asp:HiddenField ID="hfId" runat="server" />

          <div class="row">
            <!-- ParentId (nullable) -->
            <div class="input-field col s12 m6">
              <i class="material-icons prefix">account_tree</i>
              <asp:DropDownList ID="ddlParent" runat="server" CssClass="browser-default" />
              <label class="active" for="ddlParent">Parent (optional)</label>
            </div>

            <!-- Name -->
            <div class="input-field col s12 m6">
              <i class="material-icons prefix">label</i>
              <asp:TextBox ID="txtName" runat="server" CssClass="validate" MaxLength="120" />
              <label for="txtName">Name</label>
              <asp:RequiredFieldValidator ID="rfvName" runat="server"
                ControlToValidate="txtName" CssClass="val-msg"
                ErrorMessage="Name is required." />
            </div>

            <!-- Code (nullable) -->
            <div class="input-field col s12 m6">
              <i class="material-icons prefix">confirmation_number</i>
              <asp:TextBox ID="txtCode" runat="server" CssClass="validate" MaxLength="50" />
              <label for="txtCode">Code (optional)</label>
            </div>

            <!-- IsActive -->
            <div class="col s12 m6">
              <div class="switch" style="margin-top:24px">
                <label>
                  Inactive
                  <asp:CheckBox ID="chkActive" runat="server" />
                  <span class="lever"></span>
                  Active
                </label>
              </div>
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
          <span class="card-title">Categories</span>

          <div class="search-row">
            <div class="input-field" style="flex:1">
              <i class="material-icons prefix">search</i>
              <asp:TextBox ID="txtSearch" runat="server" />
              <label for="txtSearch">Search (name, code, parent)</label>
            </div>
            <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn"
              OnClick="btnSearch_Click" CausesValidation="false" />
          </div>

          <div class="table-wrap mt-16">
            <asp:GridView ID="gv" runat="server" CssClass="responsive-table highlight"
              AutoGenerateColumns="False" AllowPaging="true" PageSize="10"
              OnPageIndexChanging="gv_PageIndexChanging"
              OnSelectedIndexChanged="gv_SelectedIndexChanged"
              DataKeyNames="CategoryId">
              <Columns>
                <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                <asp:BoundField DataField="CategoryId" HeaderText="ID" />
                <asp:BoundField DataField="Name" HeaderText="Name" />
                <asp:BoundField DataField="Code" HeaderText="Code" />
                <asp:BoundField DataField="ParentName" HeaderText="Parent" />
                <asp:CheckBoxField DataField="IsActive" HeaderText="Active" />
              </Columns>
            </asp:GridView>
          </div>
        </div>
      </div>

    </ContentTemplate>
    <Triggers>
      <asp:AsyncPostBackTrigger ControlID="btnSave" EventName="Click" />
      <asp:AsyncPostBackTrigger ControlID="btnSearch" EventName="Click" />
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
