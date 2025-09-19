<%@ Page Title="Notification Settings" Language="C#" MasterPageFile="~/Site.master"
    AutoEventWireup="true" CodeBehind="NotificationSettings.aspx.cs" Inherits="BoutiquePOS.NotificationSettings" %>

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
    textarea.materialize-textarea{ min-height: 120px; }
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
            <li><b>Shop</b> is required; settings are per shop.</li>
            <li><b>Channel</b> is a short code (e.g., <i>EMAIL</i>, <i>SMS</i>, <i>SLACK</i>, <i>WEBHOOK</i>).</li>
            <li>Pick a <b>Preset</b> to auto-fill <b>ConfigJson</b>, then replace secrets (API keys, webhooks, etc.).</li>
            <li>Use the <b>Test Send</b> panel to verify your configuration before enabling.</li>
          </ul>
        </div>
      </div>

      <!-- FORM -->
      <div class="card">
        <div class="card-content">
          <span class="card-title">Notification Setting</span>
          <p class="note">Matches dbo.NotificationSetting: ShopId, Channel, IsEnabled, ConfigJson. No schema changes.</p>

          <asp:HiddenField ID="hfId" runat="server" />

          <div class="row">
            <!-- ShopId -->
            <div class="input-field col s12 m6">
              <i class="material-icons prefix">store</i>
              <asp:DropDownList ID="ddlShop" runat="server" CssClass="browser-default" />
              <label class="active" for="ddlShop">Shop</label>
              <asp:RequiredFieldValidator ID="rfvShop" runat="server"
                ControlToValidate="ddlShop" InitialValue=""
                CssClass="val-msg" ErrorMessage="Shop is required." />
            </div>

            <!-- Channel -->
            <div class="input-field col s12 m6">
              <i class="material-icons prefix">campaign</i>
              <asp:TextBox ID="txtChannel" runat="server" CssClass="validate" MaxLength="20"
                           AutoPostBack="true" OnTextChanged="txtChannel_TextChanged" />
              <label for="txtChannel">Channel (e.g., EMAIL, SMS, SLACK, WEBHOOK)</label>
              <asp:RequiredFieldValidator ID="rfvChannel" runat="server"
                ControlToValidate="txtChannel" CssClass="val-msg" ErrorMessage="Channel is required." />
            </div>

            <!-- Preset (fills ConfigJson) -->
            <div class="input-field col s12 m6">
              <i class="material-icons prefix">build</i>
              <asp:DropDownList ID="ddlPreset" runat="server" CssClass="browser-default"
                  AutoPostBack="true" OnSelectedIndexChanged="ddlPreset_SelectedIndexChanged" />
              <label class="active" for="ddlPreset">Preset (fills ConfigJson)</label>
            </div>

            <!-- IsEnabled -->
            <div class="col s12 m6">
              <div class="switch" style="margin-top:24px">
                <label>
                  Disabled
                  <asp:CheckBox ID="chkEnabled" runat="server" />
                  <span class="lever"></span>
                  Enabled
                </label>
              </div>
            </div>

            <!-- ConfigJson -->
            <div class="input-field col s12">
              <i class="material-icons prefix">code</i>
              <asp:TextBox ID="txtConfig" runat="server" TextMode="MultiLine" CssClass="materialize-textarea" />
              <label for="txtConfig">ConfigJson (valid JSON)</label>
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

      <!-- TEST SEND -->
      <div class="card">
        <div class="card-content">
          <span class="card-title"><i class="material-icons left">send</i> Test Send</span>
          <p class="note">
            Use this to verify your configuration. <b>EMAIL/SMS</b> require a target address/number.
            <b>SLACK/WEBHOOK</b> use the destination inside ConfigJson.
          </p>
          <div class="row">
            <div class="input-field col s12 m6">
              <i class="material-icons prefix">person_pin_circle</i>
              <asp:TextBox ID="txtTestTarget" runat="server" CssClass="validate" />
              <label for="txtTestTarget">Test Target (email or +E164 phone) — optional for Slack/Webhook</label>
            </div>
            <div class="input-field col s12 m6">
              <i class="material-icons prefix">sms</i>
              <asp:TextBox ID="txtTestMessage" runat="server" CssClass="validate" MaxLength="240" />
              <label for="txtTestMessage">Message (default: “This is a POS test.”)</label>
            </div>
          </div>
          <asp:Button ID="btnTest" runat="server" CssClass="btn waves-effect"
              Text="Test Send" OnClick="btnTest_Click" />
          <span class="note" style="margin-left:12px">Check your spam/junk if you don't see the email.</span>
        </div>
      </div>

      <!-- GRID -->
      <div class="card mt-16">
        <div class="card-content">
          <span class="card-title">Notification Settings</span>

          <div class="search-row">
            <div class="input-field" style="flex:1">
              <i class="material-icons prefix">search</i>
              <asp:TextBox ID="txtSearch" runat="server" />
              <label for="txtSearch">Search (shop or channel)</label>
            </div>
            <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn"
              OnClick="btnSearch_Click" CausesValidation="false" />
          </div>

          <div class="table-wrap mt-16">
            <asp:GridView ID="gv" runat="server" CssClass="responsive-table highlight"
              AutoGenerateColumns="False" AllowPaging="true" PageSize="10"
              OnPageIndexChanging="gv_PageIndexChanging"
              OnSelectedIndexChanged="gv_SelectedIndexChanged"
              DataKeyNames="NotificationSettingId">
              <Columns>
                <asp:CommandField ShowSelectButton="true" SelectText="Edit" />
                <asp:BoundField DataField="NotificationSettingId" HeaderText="ID" />
                <asp:BoundField DataField="ShopName" HeaderText="Shop" />
                <asp:BoundField DataField="Channel" HeaderText="Channel" />
                <asp:CheckBoxField DataField="IsEnabled" HeaderText="Enabled" />
              </Columns>
            </asp:GridView>
          </div>
        </div>
      </div>

    </ContentTemplate>
    <Triggers>
      <asp:AsyncPostBackTrigger ControlID="btnSave" EventName="Click" />
      <asp:AsyncPostBackTrigger ControlID="btnSearch" EventName="Click" />
      <asp:AsyncPostBackTrigger ControlID="ddlPreset" EventName="SelectedIndexChanged" />
      <asp:AsyncPostBackTrigger ControlID="txtChannel" EventName="TextChanged" />
      <asp:AsyncPostBackTrigger ControlID="btnTest" EventName="Click" />
    </Triggers>
  </asp:UpdatePanel>

  <!-- Materialize re-init after async postbacks -->
  <script type="text/javascript">
      (function () {
          function initMaterialize() {
              try {
                  if (window.M && M.updateTextFields) { M.updateTextFields(); }
                  var elems = document.querySelectorAll('select');
                  if (M.FormSelect) { M.FormSelect.init(elems); }
              } catch (_) { }
          }
          if (typeof (Sys) !== 'undefined' && Sys.WebForms && Sys.WebForms.PageRequestManager) {
              Sys.WebForms.PageRequestManager.getInstance().add_endRequest(initMaterialize);
          }
          document.addEventListener('DOMContentLoaded', initMaterialize);
      })();
  </script>
</asp:Content>
