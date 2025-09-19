using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class PermissionPage : Page
    {
        // Simple in-memory presets to speed up entry (still editable).
        private class PermPreset
        {
            public string Key; public string Group; public string Description;
            public PermPreset(string k, string g, string d) { Key = k; Group = g; Description = d; }
        }

        private static readonly List<PermPreset> Presets = new List<PermPreset>
        {
            new PermPreset("Products.View","Products","View products"),
            new PermPreset("Products.Edit","Products","Create/update products"),
            new PermPreset("Products.Delete","Products","Delete products"),
            new PermPreset("Variants.Edit","Products","Create/update product variants"),

            new PermPreset("Customers.View","Customers","View customers"),
            new PermPreset("Customers.Edit","Customers","Create/update customers"),

            new PermPreset("POS.Sale.Open","POS","Open a sale"),
            new PermPreset("POS.Sale.Complete","POS","Complete a sale"),
            new PermPreset("POS.Refund","POS","Create refunds/returns"),
            new PermPreset("POS.Discount.Override","POS","Apply manual discount override"),

            new PermPreset("Inventory.Stock.View","Inventory","View stock on hand"),
            new PermPreset("Inventory.Stock.Adjust","Inventory","Post stock adjustments"),
            new PermPreset("Inventory.Transfers.Manage","Inventory","Create/receive stock transfers"),

            new PermPreset("Purchasing.PO.Create","Purchasing","Create purchase orders"),
            new PermPreset("Purchasing.PO.Receive","Purchasing","Receive purchase orders"),

            new PermPreset("Promotions.Manage","Promotions","Create/edit promotions"),

            new PermPreset("Registers.Manage","Registers","Create/edit registers"),
            new PermPreset("Shifts.OpenClose","Registers","Open/close shifts"),

            new PermPreset("Users.Manage","Security","Create/edit users"),
            new PermPreset("Roles.Manage","Security","Create/edit roles"),
            new PermPreset("Permissions.Manage","Security","Create/edit permissions"),

            new PermPreset("Settings.Receipts.Manage","Settings","Manage receipt templates/printers"),
            new PermPreset("Settings.TaxRates.Manage","Settings","Manage tax rates"),
        };

        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadPresets();
                LoadGroups();
                LoadExistingKeys(null); // no filter initially
                BindGrid();
                JsRefresh();
            }
        }

        private void LoadPresets()
        {
            DdlPreset.Items.Clear();
            DdlPreset.Items.Add(new ListItem("-- choose a preset --", ""));
            foreach (var p in Presets)
                DdlPreset.Items.Add(new ListItem(p.Group + " • " + p.Key, p.Key));
        }

        private void LoadGroups()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT DISTINCT [Group] FROM dbo.Permission WHERE [Group] IS NOT NULL AND LTRIM(RTRIM([Group]))<>'' ORDER BY [Group];", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    DdlGroup.Items.Clear();
                    DdlGroup.Items.Add(new ListItem("-- select group --", ""));
                    while (r.Read())
                        DdlGroup.Items.Add(new ListItem(Convert.ToString(r[0]), Convert.ToString(r[0])));
                }
            }
        }

        // Load existing keys; if group is provided, filter by that group.
        private void LoadExistingKeys(string group)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT [Key] FROM dbo.Permission
                WHERE (@g IS NULL OR @g = '' OR [Group]=@g)
                ORDER BY [Key];", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@g", (object)group ?? DBNull.Value);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    DdlExistingKey.Items.Clear();
                    DdlExistingKey.Items.Add(new ListItem("-- select key --", ""));
                    while (r.Read())
                        DdlExistingKey.Items.Add(new ListItem(Convert.ToString(r[0]), Convert.ToString(r[0])));
                }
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

        protected void BtnApplyPreset_Click(object sender, EventArgs e)
        {
            var key = DdlPreset.SelectedValue;
            if (string.IsNullOrEmpty(key)) { Toast("Choose a preset first."); JsRefresh(); return; }

            var preset = Presets.Find(pp => pp.Key == key);
            if (preset != null)
            {
                // Set fields; user may still change Group/Key manually
                TxtKey.Text = preset.Key;
                TxtNewGroup.Text = ""; // prefer using dropdown for existing group
                // try select group if exists; else leave new-group field
                var li = DdlGroup.Items.FindByValue(preset.Group);
                if (li != null) { DdlGroup.ClearSelection(); li.Selected = true; }
                else { TxtNewGroup.Text = preset.Group; }
                TxtDescription.Text = preset.Description;
                LoadExistingKeys(preset.Group);
                // Select existing key if present (optional)
                var ki = DdlExistingKey.Items.FindByValue(preset.Key);
                if (ki != null) { DdlExistingKey.ClearSelection(); ki.Selected = true; }
                Toast("Preset applied. You can edit fields before saving.");
            }
            JsRefresh();
        }

        protected void DdlGroup_SelectedIndexChanged(object sender, EventArgs e)
        {
            // When group changes, reload keys filtered by that group and clear new-group text
            string group = DdlGroup.SelectedValue;
            LoadExistingKeys(group);
            JsRefresh();
        }

        protected void DdlExistingKey_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Copy selected existing key into the textbox so user can still edit before save
            if (!string.IsNullOrEmpty(DdlExistingKey.SelectedValue))
                TxtKey.Text = DdlExistingKey.SelectedValue;
            JsRefresh();
        }

        private void BindGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT PermissionId, [Key], [Group], [Description]
                FROM dbo.Permission
                WHERE (@q IS NULL OR @q = '' 
                       OR [Key] LIKE '%' + @q + '%' 
                       OR [Group] LIKE '%' + @q + '%' 
                       OR [Description] LIKE '%' + @q + '%')
                ORDER BY [Group], [Key];", con))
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
                int index = Convert.ToInt32(e.CommandArgument);
                int id = Convert.ToInt32(GV.DataKeys[index].Value);
                LoadById(id);
            }
        }

        private void LoadById(int id)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT PermissionId, [Key], [Group], [Description] FROM dbo.Permission WHERE PermissionId=@id", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@id", id);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HfPermissionId.Value = Convert.ToString(r["PermissionId"]);
                        // Group dropdown try-select; if not present, put into new-group textbox
                        string grp = Convert.ToString(r["Group"]);
                        var gi = DdlGroup.Items.FindByValue(grp);
                        DdlGroup.ClearSelection();
                        TxtNewGroup.Text = "";
                        if (gi != null) gi.Selected = true; else TxtNewGroup.Text = grp;

                        TxtKey.Text = Convert.ToString(r["Key"]);
                        TxtDescription.Text = Convert.ToString(r["Description"]);

                        // Reload keys filtered by selected group; try select matching key
                        LoadExistingKeys(gi != null ? grp : null);
                        var ki = DdlExistingKey.Items.FindByValue(TxtKey.Text);
                        DdlExistingKey.ClearSelection();
                        if (ki != null) ki.Selected = true;

                        // Try select the matching preset (if any)
                        var found = DdlPreset.Items.FindByValue(TxtKey.Text);
                        if (found != null)
                        {
                            DdlPreset.ClearSelection();
                            found.Selected = true;
                        }
                    }
                }
            }
            JsRefresh();
        }

        protected void BtnNew_Click(object sender, EventArgs e)
        {
            HfPermissionId.Value = "";
            DdlPreset.ClearSelection(); if (DdlPreset.Items.Count > 0) DdlPreset.SelectedIndex = 0;
            DdlGroup.ClearSelection(); if (DdlGroup.Items.Count > 0) DdlGroup.SelectedIndex = 0;
            DdlExistingKey.ClearSelection(); if (DdlExistingKey.Items.Count > 0) DdlExistingKey.SelectedIndex = 0;
            TxtNewGroup.Text = "";
            TxtKey.Text = "";
            TxtDescription.Text = "";
            JsRefresh();
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            // Server-side validation: must have Key, and either selected Group or New Group
            string resolvedGroup = ResolveGroup();
            if (string.IsNullOrWhiteSpace(TxtKey.Text))
            {
                Toast("Key is required.");
                JsRefresh(); return;
            }
            if (string.IsNullOrWhiteSpace(resolvedGroup))
            {
                Toast("Please select a Group or type a New Group.");
                JsRefresh(); return;
            }

            string id = HfPermissionId.Value;
            if (string.IsNullOrEmpty(id))
                InsertPermission(resolvedGroup);
            else
                UpdatePermission(Convert.ToInt32(id), resolvedGroup);

            BindGrid();
            JsRefresh();
        }

        private string ResolveGroup()
        {
            string g = (TxtNewGroup.Text ?? "").Trim();
            if (!string.IsNullOrEmpty(g)) return g;
            if (DdlGroup.SelectedIndex > 0) return DdlGroup.SelectedValue;
            return null;
        }

        private void InsertPermission(string group)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
                    INSERT INTO dbo.Permission ([Key], [Group], [Description])
                    VALUES (@k, @g, @d);", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@k", TxtKey.Text.Trim());
                    cmd.Parameters.AddWithValue("@g", group);
                    cmd.Parameters.AddWithValue("@d", (object)(TxtDescription.Text ?? "").Trim() ?? DBNull.Value);
                    cmd.ExecuteNonQuery();
                    Toast("Permission created.");
                    // refresh group/key lists to include new entries
                    LoadGroups();
                    LoadExistingKeys(group);
                    BtnNew_Click(null, null);
                }
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                    Toast("Duplicate key: a permission with this Key already exists.");
                else
                    Toast("Error: " + ex.Message);
            }
        }

        private void UpdatePermission(int id, string group)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
                    UPDATE dbo.Permission SET [Key]=@k, [Group]=@g, [Description]=@d
                    WHERE PermissionId=@id;", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@k", TxtKey.Text.Trim());
                    cmd.Parameters.AddWithValue("@g", group);
                    cmd.Parameters.AddWithValue("@d", (object)(TxtDescription.Text ?? "").Trim() ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                    Toast("Permission updated.");
                    LoadGroups();
                    LoadExistingKeys(group);
                }
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                    Toast("Duplicate key: a permission with this Key already exists.");
                else
                    Toast("Error: " + ex.Message);
            }
        }

        protected void BtnDelete_Click(object sender, EventArgs e)
        {
            int id;
            if (!int.TryParse(HfPermissionId.Value, out id))
            {
                Toast("Select a permission first.");
                return;
            }

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Permission WHERE PermissionId=@id", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                    Toast("Permission deleted.");
                    LoadGroups();
                    LoadExistingKeys(null);
                }
                BtnNew_Click(null, null);
                BindGrid();
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547)
                    Toast("Cannot delete: this permission is assigned to one or more roles.");
                else
                    Toast("Error: " + ex.Message);
            }
            JsRefresh();
        }
    }
}
