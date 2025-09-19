using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class DevicesPage : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }
        private bool WildcardExists(int registerId)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(
                "SELECT 1 FROM dbo.Device WHERE RegisterId=@r AND DeviceFingerprint='*' AND IsTrusted=1", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@r", registerId);
                object o = cmd.ExecuteScalar();
                return o != null;
            }
        }

        private void EnsureWildcard(int registerId, bool enable)
        {
            if (enable)
            {
                // Upsert wildcard row (unique on RegisterId + DeviceFingerprint)
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
MERGE dbo.Device AS t
USING (SELECT @r AS RegisterId, N'*' AS DeviceFingerprint) AS s
ON (t.RegisterId = s.RegisterId AND t.DeviceFingerprint = s.DeviceFingerprint)
WHEN MATCHED THEN UPDATE SET IsTrusted = 1, DeviceLabel = N'[Wildcard]', CreatedAtUtc = CreatedAtUtc
WHEN NOT MATCHED THEN
  INSERT (RegisterId, DeviceLabel, DeviceFingerprint, IsTrusted)
  VALUES (@r, N'[Wildcard]', N'*', 1);", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@r", registerId);
                    cmd.ExecuteNonQuery();
                }
            }
            else
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(
                    "DELETE FROM dbo.Device WHERE RegisterId=@r AND DeviceFingerprint='*'", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@r", registerId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        protected void BtnToggleAllowAll_Click(object sender, EventArgs e)
        {
            int regId;
            if (!int.TryParse(DdlRegister.SelectedValue, out regId))
            {
                Toast("Select a register first.");
                return;
            }

            bool on = !WildcardExists(regId);
            try
            {
                EnsureWildcard(regId, on);
                Toast(on ? "ALLOW-ALL enabled for this register." : "ALLOW-ALL disabled for this register.");
                BindGrid(); // so the [Wildcard] row appears/disappears
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                    Toast("A wildcard already exists for this register.");
                else if (ex.Number == 547)
                    Toast("Cannot change wildcard due to related records.");
                else
                    Toast("Error: " + ex.Message);
            }
            RefreshAllowAllButton();
            JsRefresh();
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadRegisters();
                BindGrid();
                RefreshAllowAllButton(); // <— add
                JsRefresh();
            }
        }

        private void Toast(string message)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "toast",
                "M.toast({html: " + ToJsString(message) + "});", true);
        }

        private string ToJsString(string s)
        {
            if (s == null) s = "";
            return "'" + s.Replace("\\", "\\\\").Replace("'", "\\'") + "'";
        }

        private void JsRefresh()
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "mupd", "setTimeout(function(){M.updateTextFields();},0);", true);
        }

        private void LoadRegisters()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT r.RegisterId, sh.Code + '-' + r.Code AS Label
                FROM dbo.Register r
                INNER JOIN dbo.Shop sh ON sh.ShopId = r.ShopId
                WHERE r.IsActive=1 AND sh.IsActive=1
                ORDER BY sh.Code, r.Code;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    DdlRegister.Items.Clear();
                    DdlRegister.Items.Add(new ListItem("-- select register --", ""));
                    while (r.Read())
                        DdlRegister.Items.Add(new ListItem(Convert.ToString(r["Label"]), Convert.ToString(r["RegisterId"])));
                }
            }
        }

        private void BindGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT d.DeviceId, d.DeviceLabel, d.DeviceFingerprint, d.IsTrusted, d.CreatedAtUtc,
                       (sh.Code + '-' + r.Code) AS RegisterCode
                FROM dbo.Device d
                INNER JOIN dbo.Register r ON r.RegisterId = d.RegisterId
                INNER JOIN dbo.Shop sh ON sh.ShopId = r.ShopId
                WHERE (@q IS NULL OR @q = '' 
                       OR d.DeviceLabel LIKE '%' + @q + '%' 
                       OR d.DeviceFingerprint LIKE '%' + @q + '%'
                       OR r.Code LIKE '%' + @q + '%' 
                       OR sh.Code LIKE '%' + @q + '%')
                ORDER BY d.DeviceId DESC;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@q", (object)TxtSearch.Text ?? DBNull.Value);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    GV.DataSource = dt;
                    GV.DataBind();
                }
            }
        }

        protected void BtnSearch_Click(object sender, EventArgs e)
        {
            GV.PageIndex = 0;
            BindGrid();
            JsRefresh();
        }

        protected void GV_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            GV.PageIndex = e.NewPageIndex;
            BindGrid();
            JsRefresh();
        }

        protected void GV_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "select")
            {
                int i = Convert.ToInt32(e.CommandArgument);
                int id = Convert.ToInt32(GV.DataKeys[i].Value);
                LoadById(id);
            }
        }

        private void LoadById(int id)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT DeviceId, RegisterId, DeviceLabel, DeviceFingerprint, IsTrusted FROM dbo.Device WHERE DeviceId=@id", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@id", id);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HfDeviceId.Value = Convert.ToString(r["DeviceId"]);
                        DdlRegister.SelectedValue = Convert.ToString(r["RegisterId"]);
                        TxtLabel.Text = Convert.ToString(r["DeviceLabel"]);
                        TxtFingerprint.Text = Convert.ToString(r["DeviceFingerprint"]);
                        ChkTrusted.Checked = Convert.ToBoolean(r["IsTrusted"]);
                    }
                }
            }
            JsRefresh();
        }

        protected void BtnNew_Click(object sender, EventArgs e)
        {
            HfDeviceId.Value = "";
            DdlRegister.SelectedIndex = 0;
            TxtLabel.Text = "";
            TxtFingerprint.Text = "";
            ChkTrusted.Checked = false;
            JsRefresh();
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { JsRefresh(); return; }

            int regId;
            if (!int.TryParse(DdlRegister.SelectedValue, out regId))
            {
                Toast("Select a register.");
                return;
            }

            string id = HfDeviceId.Value;
            if (string.IsNullOrEmpty(id))
                InsertDevice(regId);
            else
                UpdateDevice(Convert.ToInt32(id), regId);

            BindGrid();
            JsRefresh();
        }

        private void InsertDevice(int registerId)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
                    INSERT INTO dbo.Device (RegisterId, DeviceLabel, DeviceFingerprint, IsTrusted)
                    VALUES (@r, @l, @f, @t);", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@r", registerId);
                    cmd.Parameters.AddWithValue("@l", TxtLabel.Text.Trim());
                    cmd.Parameters.AddWithValue("@f", TxtFingerprint.Text.Trim());
                    cmd.Parameters.AddWithValue("@t", ChkTrusted.Checked ? 1 : 0);
                    cmd.ExecuteNonQuery();
                    Toast("Device created.");
                    BtnNew_Click(null, null);
                }
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                    Toast("Duplicate: this register already has a device with the same fingerprint.");
                else
                    Toast("Error: " + ex.Message);
            }
        }

        private void UpdateDevice(int id, int registerId)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
                    UPDATE dbo.Device 
                    SET RegisterId=@r, DeviceLabel=@l, DeviceFingerprint=@f, IsTrusted=@t
                    WHERE DeviceId=@id;", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.Parameters.AddWithValue("@r", registerId);
                    cmd.Parameters.AddWithValue("@l", TxtLabel.Text.Trim());
                    cmd.Parameters.AddWithValue("@f", TxtFingerprint.Text.Trim());
                    cmd.Parameters.AddWithValue("@t", ChkTrusted.Checked ? 1 : 0);
                    cmd.ExecuteNonQuery();
                    Toast("Device updated.");
                }
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                    Toast("Duplicate: this register already has a device with the same fingerprint.");
                else
                    Toast("Error: " + ex.Message);
            }
        }
        private void RefreshAllowAllButton()
        {
            int regId;
            if (int.TryParse(DdlRegister.SelectedValue, out regId))
            {
                bool enabled = WildcardExists(regId);
                BtnToggleAllowAll.Text = enabled
                    ? "Disable ALLOW-ALL for this register"
                    : "Enable ALLOW-ALL for this register";
            }
            else
            {
                BtnToggleAllowAll.Text = "Allow all devices for selected register";
            }
        }

        protected void BtnDelete_Click(object sender, EventArgs e)
        {
            int id;
            if (!int.TryParse(HfDeviceId.Value, out id))
            {
                Toast("Select a device first.");
                return;
            }

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Device WHERE DeviceId=@id", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                    Toast("Device deleted.");
                }
                BtnNew_Click(null, null);
                BindGrid();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547)
                    Toast("Cannot delete: device is referenced by other records.");
                else
                    Toast("Error: " + ex.Message);
            }
            JsRefresh();
        }
    }
}
