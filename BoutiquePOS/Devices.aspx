<%@ Page Title="Devices" Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true"
    CodeBehind="Devices.aspx.cs" Inherits="BoutiquePOS.DevicesPage" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .input-field i.prefix { top: .75rem; }
        .val-msg { margin-left: 3rem; }
        .responsive-table-wrapper { overflow-x:auto; }
        .switch label input[type=checkbox]:checked + .lever::after { left: 1.5rem; }
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <asp:ScriptManagerProxy ID="ScriptManagerProxy1" runat="server" />

    <asp:UpdatePanel ID="UP" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <!-- Quick help -->
<div class="row">
    <div class="col s12 m7">
        <div class="card">
            <div class="card-content">
                <span class="card-title"><i class="material-icons left">help_outline</i>How to use</span>
                <ol class="grey-text text-darken-1" style="padding-left:18px">
                    <li>Select a <b>Register</b> (drop-down shows active registers grouped by shop code).</li>
                    <li>Enter a readable <b>Device Label</b> (e.g., “Front iPad”, “Counter PC”).</li>
                    <li>Paste the <b>Device Fingerprint</b> captured by your login/trust flow.</li>
                    <li>Toggle <b>Trusted</b> if this device is allowed to start/register sales.</li>
                    <li>Click <b>Save</b>. Use <b>New</b> to clear; <b>Delete</b> to remove the selected device.</li>
                    <li>Use the grid on the right to <b>select-to-edit</b>; the search box filters by label, fingerprint, or register.</li>
                </ol>
                <small class="grey-text">Note: Device fingerprint must be unique per register (<b>RegisterId + DeviceFingerprint</b>).</small>
            </div>
        </div>
    </div>
</div>

            <!-- Actions: Auto-capture fingerprint & Allow-all toggle -->
<div class="row">
  <div class="col s12 m7">
    <div class="card">
      <div class="card-content">
        <span class="card-title"><i class="material-icons left">bolt</i>Device Tools</span>
        <div class="row" style="margin-bottom:0">
          <div class="col s12" style="margin-bottom:8px">
            <asp:Button ID="BtnAutoFingerprint" runat="server" Text="Auto-capture Fingerprint"
                CssClass="btn" OnClientClick="captureFingerprint(); return false;" />
            <asp:Button ID="BtnToggleAllowAll" runat="server" Text="Allow all devices for selected register"
                CssClass="btn grey darken-1" OnClick="BtnToggleAllowAll_Click" />
          </div>
          <div class="col s12">
            <small class="grey-text">
              Tip: Browsers do <b>not</b> expose MAC addresses. The Auto-capture button
              computes a stable <b>SHA-256</b> fingerprint from non-sensitive signals
              (UA, platform, languages, timezone, hardware threads, WebGL renderer, etc.)
              and fills the <b>Device Fingerprint</b> field for you.
            </small>
          </div>
        </div>
      </div>
    </div>
  </div>
</div>



            <div class="row">
                <div class="col s12">
                    <h5><i class="material-icons left">devices</i>Devices</h5>
                    <span class="grey-text text-darken-1">Trusted devices bound to registers.</span>
                </div>
            </div>

            <asp:ValidationSummary ID="VS" runat="server" CssClass="red-text val-msg" />

            <!-- Form -->
            <div class="row">
                <div class="col s12 m5">
                    <div class="card">
                        <div class="card-content">
                            <div class="row">

                                <div class="input-field col s12">
                                    <i class="material-icons prefix">point_of_sale</i>
                                    <asp:DropDownList ID="DdlRegister" runat="server" CssClass="browser-default"></asp:DropDownList>
                                    <label class="active">Register</label>
                                    <asp:RequiredFieldValidator ID="ReqReg" runat="server" ControlToValidate="DdlRegister"
                                        InitialValue="" ErrorMessage="Register is required." CssClass="red-text val-msg" />
                                </div>

                                <div class="input-field col s12">
                                    <i class="material-icons prefix">label</i>
                                    <asp:TextBox ID="TxtLabel" runat="server" MaxLength="100"></asp:TextBox>
                                    <label for="TxtLabel">Device Label</label>
                                    <asp:RequiredFieldValidator ID="ReqLabel" runat="server" ControlToValidate="TxtLabel"
                                        ErrorMessage="Device label is required." CssClass="red-text val-msg" />
                                </div>

                                <div class="input-field col s12">
                                    <i class="material-icons prefix">fingerprint</i>
                                    <asp:TextBox ID="TxtFingerprint" runat="server" MaxLength="200"></asp:TextBox>
                                    <label for="TxtFingerprint">Device Fingerprint</label>
                                    <asp:RequiredFieldValidator ID="ReqFp" runat="server" ControlToValidate="TxtFingerprint"
                                        ErrorMessage="Device fingerprint is required." CssClass="red-text val-msg" />
                                </div>

                                <div class="col s12">
                                    <div class="switch">
                                        <label>
                                            <span class="grey-text">Not Trusted</span>
                                            <asp:CheckBox ID="ChkTrusted" runat="server" />
                                            <span class="lever"></span>
                                            <span class="grey-text">Trusted</span>
                                        </label>
                                    </div>
                                </div>

                                <asp:HiddenField ID="HfDeviceId" runat="server" />

                                <div class="col s12" style="margin-top:8px">
                                    <asp:Button ID="BtnSave" runat="server" CssClass="btn" Text="Save" OnClick="BtnSave_Click" />
                                    <asp:Button ID="BtnNew" runat="server" CssClass="btn grey lighten-1" Text="New" OnClick="BtnNew_Click" />
                                    <asp:Button ID="BtnDelete" runat="server" CssClass="btn red lighten-1" Text="Delete" OnClick="BtnDelete_Click"
                                        OnClientClick="return confirm('Delete this device?');" />
                                </div>

                                <div class="col s12" style="margin-top:8px">
                                    <small class="grey-text">Unique constraint: (RegisterId, DeviceFingerprint).</small>
                                </div>

                            </div>
                        </div>
                    </div>
                </div>

                <!-- Grid -->
                <div class="col s12 m7">
                    <div class="card">
                        <div class="card-content">
                            <div class="row search-row" style="margin-bottom:0;">
                                <div class="input-field col s12">
                                    <i class="material-icons prefix">search</i>
                                    <asp:TextBox ID="TxtSearch" runat="server" AutoPostBack="true" OnTextChanged="BtnSearch_Click" />
                                    <label for="TxtSearch">Search by label, fingerprint, register...</label>
                                </div>
                            </div>

                            <div class="responsive-table-wrapper">
                                <asp:GridView ID="GV" runat="server" CssClass="striped responsive-table"
                                    AutoGenerateColumns="false" AllowPaging="true" PageSize="10"
                                    OnPageIndexChanging="GV_PageIndexChanging"
                                    OnRowCommand="GV_RowCommand" DataKeyNames="DeviceId">
                                    <Columns>
                                        <asp:ButtonField CommandName="select" Text="select" HeaderText="Select" />
                                        <asp:BoundField DataField="DeviceId" HeaderText="ID" />
                                        <asp:BoundField DataField="RegisterCode" HeaderText="Register" />
                                        <asp:BoundField DataField="DeviceLabel" HeaderText="Label" />
                                        <asp:BoundField DataField="DeviceFingerprint" HeaderText="Fingerprint" />
                                        <asp:CheckBoxField DataField="IsTrusted" HeaderText="Trusted" />
                                        <asp:BoundField DataField="CreatedAtUtc" HeaderText="Created (UTC)" />
                                    </Columns>
                                </asp:GridView>
                            </div>

                        </div>
                    </div>
                </div>
            </div>
            <script type="text/javascript">
  // Minimal overlap fix on icon prefixes after async updates
  Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function() {
    setTimeout(function(){ M.updateTextFields(); }, 0);
  });

  // Utility: hash to hex
  function toHex(buffer) {
    var b = new Uint8Array(buffer), s = '';
    for (var i = 0; i < b.length; i++) {
      var h = b[i].toString(16);
      if (h.length < 2) h = '0' + h;
      s += h;
    }
    return s;
  }

  // Build a browser-safe fingerprint (no MAC; privacy-friendly)
  async function captureFingerprint() {
    try {
      var glRenderer = '';
      try {
        var canvas = document.createElement('canvas');
        var gl = canvas.getContext('webgl') || canvas.getContext('experimental-webgl');
        if (gl) {
          var debugInfo = gl.getExtension('WEBGL_debug_renderer_info');
          if (debugInfo) {
            glRenderer = gl.getParameter(debugInfo.UNMASKED_RENDERER_WEBGL) || '';
          }
        }
      } catch (e) { /* ignore */ }

      var data = [
        navigator.userAgent || '',
        navigator.platform || '',
        (navigator.languages && navigator.languages.join(',')) || navigator.language || '',
        Intl.DateTimeFormat().resolvedOptions().timeZone || '',
        (navigator.hardwareConcurrency || '').toString(),
        (navigator.deviceMemory || '').toString(),
        glRenderer
      ].join('|');

      var enc = new TextEncoder();
      var digest = await crypto.subtle.digest('SHA-256', enc.encode(data));
      var hex = toHex(digest);

      // Fill the ASP.NET textbox
      var txt = document.getElementById('<%= TxtFingerprint.ClientID %>');
      if (txt) { txt.value = hex; M.updateTextFields(); }
      M.toast({html: 'Fingerprint captured.'});
    } catch (e) {
      // Fallback: random GUID-ish value
      var fallback = 'fp-' + (Date.now().toString(36) + '-' + Math.random().toString(36).slice(2));
      var txt = document.getElementById('<%= TxtFingerprint.ClientID %>');
      if (txt) { txt.value = fallback; M.updateTextFields(); }
      M.toast({html: 'Could not compute fingerprint reliably; using a fallback.'});
    }
  }
            </script>

        </ContentTemplate>
    </asp:UpdatePanel>
</asp:Content>
