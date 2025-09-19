<%@ Page Title="Loyalty Tiers" Language="C#" MasterPageFile="~/Site.master"
    AutoEventWireup="true" CodeBehind="LoyaltyTiers.aspx.cs" Inherits="BoutiquePOS.LoyaltyTiers" %>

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
            <div class="card blue lighten-5">
  <div class="card-content">
    <span class="card-title"><i class="material-icons left">info</i> Tips &amp; How to Use</span>
    <ul class="browser-default">
      <li><b>Shop:</b> Select a shop to scope the tier (or leave blank for global tiers).</li>
      <li><b>Code:</b> Short unique identifier (e.g. SILVER, GOLD). Must be unique.</li>
      <li><b>Name:</b> Friendly display name shown to staff and customers.</li>
      <li><b>PointRate:</b> Number of points earned per unit of currency spent (e.g. 1.00 = 1 point per $1).</li>
      <li><b>MinSpend:</b> Optional minimum spend to qualify for this tier. Leave empty if none.</li>
      <li>Use <b>New</b> to clear the form, <b>Save</b> to insert or update, <b>Delete</b> to remove.</li>
      <li>Search box below lets you filter by shop, code, or name.</li>
    </ul>
  </div>
</div>

            <!-- FORM CARD -->
            <div class="card">
                <div class="card-content">
                    <span class="card-title">Loyalty Tier</span>
                    <p class="note">Required fields only. Matches dbo.LoyaltyTier columns (ShopId, Code, Name, PointRate, MinSpend).</p>

                    <asp:HiddenField ID="hfId" runat="server" />

                    <div class="row">
                        <!-- ShopId (nullable) -->
                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">store</i>
                            <asp:DropDownList ID="ddlShop" runat="server" CssClass="browser-default" />
                            <label class="active" for="ddlShop">Shop (optional)</label>
                        </div>

                        <!-- Code -->
                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">confirmation_number</i>
                            <asp:TextBox ID="txtCode" runat="server" CssClass="validate" MaxLength="40" />
                            <label for="txtCode">Code</label>
                            <asp:RequiredFieldValidator ID="rfvCode" runat="server"
                                ControlToValidate="txtCode" CssClass="val-msg"
                                ErrorMessage="Code is required." />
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

                        <!-- PointRate -->
                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">percent</i>
                            <asp:TextBox ID="txtPointRate" runat="server" CssClass="validate" />
                            <label for="txtPointRate">PointRate (e.g., 1.000000)</label>
                            <asp:RequiredFieldValidator ID="rfvPointRate" runat="server"
                                ControlToValidate="txtPointRate" CssClass="val-msg"
                                ErrorMessage="PointRate is required." />
                            <asp:RegularExpressionValidator ID="revPointRate" runat="server"
                                ControlToValidate="txtPointRate" CssClass="val-msg"
                                ValidationExpression="^\d+(\.\d{1,6})?$"
                                ErrorMessage="Enter a number with up to 6 decimals." />
                        </div>

                        <!-- MinSpend (nullable) -->
                        <div class="input-field col s12 m6">
                            <i class="material-icons prefix">payments</i>
                            <asp:TextBox ID="txtMinSpend" runat="server" CssClass="validate" />
                            <label for="txtMinSpend">MinSpend (optional, e.g., 100.00)</label>
                            <asp:RegularExpressionValidator ID="revMinSpend" runat="server"
                                ControlToValidate="txtMinSpend" CssClass="val-msg"
                                ValidationExpression="^\d+(\.\d{1,4})?$"
                                ErrorMessage="Enter a number with up to 4 decimals." />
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

            <!-- GRID CARD -->
            <div class="card mt-16">
                <div class="card-content">
                    <span class="card-title">Loyalty Tiers</span>

                    <div class="search-row">
                        <div class="input-field" style="flex:1">
                            <i class="material-icons prefix">search</i>
                            <asp:TextBox ID="txtSearch" runat="server" />
                            <label for="txtSearch">Search (shop, code, name)</label>
                        </div>
                        <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn"
                            OnClick="btnSearch_Click" CausesValidation="false" />
                    </div>

                    <div class="table-wrap mt-16">
                        <asp:GridView ID="gv" runat="server" CssClass="responsive-table highlight"
                            AutoGenerateColumns="False" AllowPaging="true" PageSize="10"
                            OnPageIndexChanging="gv_PageIndexChanging"
                            OnSelectedIndexChanged="gv_SelectedIndexChanged"
                            DataKeyNames="LoyaltyTierId">
                            <Columns>
                                <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                                <asp:BoundField DataField="LoyaltyTierId" HeaderText="ID" />
                                <asp:BoundField DataField="ShopName" HeaderText="Shop" />
                                <asp:BoundField DataField="Code" HeaderText="Code" />
                                <asp:BoundField DataField="Name" HeaderText="Name" />
                                <asp:BoundField DataField="PointRate" HeaderText="PointRate" />
                                <asp:BoundField DataField="MinSpend" HeaderText="MinSpend" />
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
