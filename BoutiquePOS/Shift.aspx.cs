using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class ShiftPage : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadShops();
                LoadUsers();
                LoadRegisters(); // based on selected shop (if any)
                BindGrid();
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

        protected void DdlShop_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadRegisters();
            JsRefresh();
        }

        private void LoadShops()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT ShopId, Code + ' - ' + Name AS Label FROM dbo.Shop WHERE IsActive=1 ORDER BY Code;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    DdlShop.Items.Clear();
                    DdlShop.Items.Add(new ListItem("-- select shop --", ""));
                    while (r.Read())
                        DdlShop.Items.Add(new ListItem(Convert.ToString(r["Label"]), Convert.ToString(r["ShopId"])));
                }
            }
        }

        private void LoadRegisters()
        {
            int shopId;
            int.TryParse(DdlShop.SelectedValue, out shopId);

            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT r.RegisterId, (sh.Code + '-' + r.Code) AS Label
                FROM dbo.Register r
                INNER JOIN dbo.Shop sh ON sh.ShopId=r.ShopId
                WHERE r.IsActive=1 AND sh.IsActive=1
                  AND (@shopId=0 OR r.ShopId=@shopId)
                ORDER BY sh.Code, r.Code;", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@shopId", shopId);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    DdlRegister.Items.Clear();
                    DdlRegister.Items.Add(new ListItem("-- select register --", ""));
                    while (r.Read())
                        DdlRegister.Items.Add(new ListItem(Convert.ToString(r["Label"]), Convert.ToString(r["RegisterId"])));
                }
            }
        }

        private void LoadUsers()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT UserId, Username + ' (' + FirstName + ' ' + LastName + ')' AS Label FROM dbo.[User] WHERE IsBlocked=0 ORDER BY Username;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    DdlOpenedBy.Items.Clear();
                    DdlOpenedBy.Items.Add(new ListItem("-- select user --", ""));
                    while (r.Read())
                        DdlOpenedBy.Items.Add(new ListItem(Convert.ToString(r["Label"]), Convert.ToString(r["UserId"])));
                }
            }
        }

        private void BindGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT shf.ShiftId,
                       sh.Code AS ShopCode,
                       (sh.Code + '-' + r.Code) AS RegisterCode,
                       u.Username AS OpenedByUser,
                       shf.OpenedAtUtc, shf.ClosedAtUtc,
                       shf.OpeningFloat, shf.ClosingCash,
                       shf.Status
                FROM dbo.Shift shf
                INNER JOIN dbo.Register r ON r.RegisterId=shf.RegisterId
                INNER JOIN dbo.Shop sh ON sh.ShopId=shf.ShopId
                INNER JOIN dbo.[User] u ON u.UserId=shf.OpenedBy
                WHERE (@q IS NULL OR @q = ''
                       OR sh.Code LIKE '%' + @q + '%'
                       OR r.Code LIKE '%' + @q + '%'
                       OR u.Username LIKE '%' + @q + '%'
                       OR shf.Status LIKE '%' + @q + '%')
                ORDER BY shf.ShiftId DESC;", con))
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
            using (SqlCommand cmd = new SqlCommand(@"SELECT ShiftId, ShopId, RegisterId, OpenedBy, OpenedAtUtc, ClosedBy, ClosedAtUtc, OpeningFloat, ClosingCash, Status FROM dbo.Shift WHERE ShiftId=@id", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@id", id);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HfShiftId.Value = Convert.ToString(r["ShiftId"]);
                        DdlShop.SelectedValue = Convert.ToString(r["ShopId"]);
                        LoadRegisters(); // reload for selected shop
                        DdlRegister.SelectedValue = Convert.ToString(r["RegisterId"]);
                        DdlOpenedBy.SelectedValue = Convert.ToString(r["OpenedBy"]);
                        TxtOpeningFloat.Text = Convert.ToString(r["OpeningFloat"]);
                        TxtClosingCash.Text = Convert.ToString(r["ClosingCash"] == DBNull.Value ? "" : r["ClosingCash"]);
                        DdlStatus.SelectedValue = Convert.ToString(r["Status"]);
                    }
                }
            }
            JsRefresh();
        }

        protected void BtnNew_Click(object sender, EventArgs e)
        {
            HfShiftId.Value = "";
            DdlShop.SelectedIndex = 0;
            DdlRegister.Items.Clear(); DdlRegister.Items.Add(new ListItem("-- select register --", ""));
            DdlOpenedBy.SelectedIndex = 0;
            TxtOpeningFloat.Text = "";
            TxtClosingCash.Text = "";
            DdlStatus.SelectedValue = "OPEN";
            JsRefresh();
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { JsRefresh(); return; }

            int shopId, registerId, openedBy;
            if (!int.TryParse(DdlShop.SelectedValue, out shopId) || shopId <= 0) { Toast("Select a shop."); return; }
            if (!int.TryParse(DdlRegister.SelectedValue, out registerId) || registerId <= 0) { Toast("Select a register."); return; }
            if (!int.TryParse(DdlOpenedBy.SelectedValue, out openedBy) || openedBy <= 0) { Toast("Select the opening user."); return; }

            decimal openingFloat;
            if (!decimal.TryParse(string.IsNullOrWhiteSpace(TxtOpeningFloat.Text) ? "0" : TxtOpeningFloat.Text, out openingFloat)) { Toast("Invalid Opening Float."); return; }

            string id = HfShiftId.Value;
            if (string.IsNullOrEmpty(id))
                InsertShift(shopId, registerId, openedBy, openingFloat);
            else
                UpdateShift(Convert.ToInt32(id), shopId, registerId, openedBy, openingFloat);

            BindGrid();
            JsRefresh();
        }

        private void InsertShift(int shopId, int registerId, int openedBy, decimal openingFloat)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
                    INSERT INTO dbo.Shift (ShopId, RegisterId, OpenedBy, OpenedAtUtc, OpeningFloat, Status)
                    VALUES (@shop, @reg, @openedBy, SYSUTCDATETIME(), @openFloat, @status);", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@shop", shopId);
                    cmd.Parameters.AddWithValue("@reg", registerId);
                    cmd.Parameters.AddWithValue("@openedBy", openedBy);
                    cmd.Parameters.AddWithValue("@openFloat", openingFloat);
                    cmd.Parameters.AddWithValue("@status", DdlStatus.SelectedValue);
                    cmd.ExecuteNonQuery();
                    Toast("Shift created.");
                    BtnNew_Click(null, null);
                }
            }
            catch (SqlException ex)
            {
                Toast("Error: " + ex.Message);
            }
        }

        private void UpdateShift(int id, int shopId, int registerId, int openedBy, decimal openingFloat)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
                    UPDATE dbo.Shift
                    SET ShopId=@shop, RegisterId=@reg, OpenedBy=@openedBy, OpeningFloat=@openFloat, Status=@status
                    WHERE ShiftId=@id;", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.Parameters.AddWithValue("@shop", shopId);
                    cmd.Parameters.AddWithValue("@reg", registerId);
                    cmd.Parameters.AddWithValue("@openedBy", openedBy);
                    cmd.Parameters.AddWithValue("@openFloat", openingFloat);
                    cmd.Parameters.AddWithValue("@status", DdlStatus.SelectedValue);
                    cmd.ExecuteNonQuery();
                    Toast("Shift updated.");
                }
            }
            catch (SqlException ex)
            {
                Toast("Error: " + ex.Message);
            }
        }

        protected void BtnClose_Click(object sender, EventArgs e)
        {
            int id;
            if (!int.TryParse(HfShiftId.Value, out id)) { Toast("Select a shift first."); return; }

            decimal closingCash = 0m;
            decimal.TryParse(string.IsNullOrWhiteSpace(TxtClosingCash.Text) ? "0" : TxtClosingCash.Text, out closingCash);

            int userId = 0;
            if (Session["UserId"] != null) int.TryParse(Session["UserId"].ToString(), out userId);

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
                    UPDATE dbo.Shift
                    SET ClosedBy=@user, ClosedAtUtc=SYSUTCDATETIME(), ClosingCash=@cash, Status='CLOSED'
                    WHERE ShiftId=@id;", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@id", id);
                    if (userId > 0) cmd.Parameters.AddWithValue("@user", userId); else cmd.Parameters.AddWithValue("@user", DBNull.Value);
                    cmd.Parameters.AddWithValue("@cash", closingCash);
                    cmd.ExecuteNonQuery();
                    Toast("Shift closed.");
                    BindGrid();
                }
            }
            catch (SqlException ex)
            {
                Toast("Error: " + ex.Message);
            }
            JsRefresh();
        }

        protected void BtnDelete_Click(object sender, EventArgs e)
        {
            int id;
            if (!int.TryParse(HfShiftId.Value, out id)) { Toast("Select a shift first."); return; }

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Shift WHERE ShiftId=@id", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                    Toast("Shift deleted.");
                    BtnNew_Click(null, null);
                    BindGrid();
                }
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547)
                    Toast("Cannot delete: shift is referenced by other records.");
                else
                    Toast("Error: " + ex.Message);
            }
            JsRefresh();
        }
    }
}
