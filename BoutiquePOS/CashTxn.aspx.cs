using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using BoutiquePOS.Data;

namespace BoutiquePOS
{
    public partial class CashTxnPage : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            this.UnobtrusiveValidationMode = System.Web.UI.UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadShifts();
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

        private void LoadShifts()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT sh.ShiftId, (s.Code + '-' + r.Code + ' #' + CAST(sh.ShiftId AS NVARCHAR(10)) + ' [' + sh.Status + ']') AS Label
                FROM dbo.Shift sh
                INNER JOIN dbo.Register r ON r.RegisterId=sh.RegisterId
                INNER JOIN dbo.Shop s ON s.ShopId=sh.ShopId
                ORDER BY sh.Status DESC, sh.ShiftId DESC;", con))
            {
                Db.EnsureOpen(con);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    DdlShift.Items.Clear();
                    DdlShift.Items.Add(new ListItem("-- select shift --", ""));
                    while (r.Read())
                        DdlShift.Items.Add(new ListItem(Convert.ToString(r["Label"]), Convert.ToString(r["ShiftId"])));
                }
            }
        }

        private void BindGrid()
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT ct.CashTxnId, ct.ShiftId, ct.TxnType, ct.Amount, ct.Notes, ct.RefTable, ct.RefId, ct.CreatedAtUtc,
                       (s.Code + '-' + r.Code) AS RegisterCode
                FROM dbo.CashTxn ct
                INNER JOIN dbo.Shift sh ON sh.ShiftId=ct.ShiftId
                INNER JOIN dbo.Register r ON r.RegisterId=sh.RegisterId
                INNER JOIN dbo.Shop s ON s.ShopId=sh.ShopId
                WHERE (@q IS NULL OR @q=''
                       OR ct.TxnType LIKE '%' + @q + '%'
                       OR ct.Notes LIKE '%' + @q + '%'
                       OR ct.RefTable LIKE '%' + @q + '%'
                       OR CAST(ct.RefId AS NVARCHAR(20)) LIKE '%' + @q + '%')
                ORDER BY ct.CashTxnId DESC;", con))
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
                long id = Convert.ToInt64(GV.DataKeys[i].Value);
                LoadById(id);
            }
        }

        private void LoadById(long id)
        {
            using (SqlConnection con = Db.GetConnection())
            using (SqlCommand cmd = new SqlCommand(@"SELECT CashTxnId, ShiftId, TxnType, Amount, Notes, RefTable, RefId FROM dbo.CashTxn WHERE CashTxnId=@id", con))
            {
                Db.EnsureOpen(con);
                cmd.Parameters.AddWithValue("@id", id);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        HfCashTxnId.Value = Convert.ToString(r["CashTxnId"]);
                        DdlShift.SelectedValue = Convert.ToString(r["ShiftId"]);
                        TxtTxnType.Text = Convert.ToString(r["TxnType"]);
                        TxtAmount.Text = Convert.ToString(r["Amount"]);
                        TxtNotes.Text = Convert.ToString(r["Notes"]);
                        TxtRefTable.Text = Convert.ToString(r["RefTable"]);
                        TxtRefId.Text = Convert.ToString(r["RefId"]);
                    }
                }
            }
            JsRefresh();
        }

        protected void BtnNew_Click(object sender, EventArgs e)
        {
            HfCashTxnId.Value = "";
            DdlShift.SelectedIndex = 0;
            TxtTxnType.Text = "";
            TxtAmount.Text = "";
            TxtNotes.Text = "";
            TxtRefTable.Text = "";
            TxtRefId.Text = "";
            JsRefresh();
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) { JsRefresh(); return; }

            int shiftId;
            if (!int.TryParse(DdlShift.SelectedValue, out shiftId) || shiftId <= 0) { Toast("Select a shift."); return; }

            decimal amt;
            if (!decimal.TryParse(string.IsNullOrWhiteSpace(TxtAmount.Text) ? "0" : TxtAmount.Text, out amt)) { Toast("Invalid amount."); return; }

            string id = HfCashTxnId.Value;
            if (string.IsNullOrEmpty(id))
                InsertTxn(shiftId, amt);
            else
                UpdateTxn(Convert.ToInt64(id), shiftId, amt);

            BindGrid();
            JsRefresh();
        }

        private void InsertTxn(int shiftId, decimal amt)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
                    INSERT INTO dbo.CashTxn (ShiftId, TxnType, Amount, Notes, RefTable, RefId)
                    VALUES (@shift, @type, @amt, @notes, @reft, @refid);", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@shift", shiftId);
                    cmd.Parameters.AddWithValue("@type", TxtTxnType.Text.Trim());
                    cmd.Parameters.AddWithValue("@amt", amt);
                    cmd.Parameters.AddWithValue("@notes", (object)(TxtNotes.Text ?? "").Trim() ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@reft", (object)(TxtRefTable.Text ?? "").Trim() ?? DBNull.Value);
                    object refIdObj;
                    int refIdVal;
                    if (int.TryParse(TxtRefId.Text, out refIdVal)) refIdObj = refIdVal; else refIdObj = DBNull.Value;
                    cmd.Parameters.AddWithValue("@refid", refIdObj);
                    cmd.ExecuteNonQuery();
                    Toast("Transaction created.");
                    BtnNew_Click(null, null);
                }
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                    Toast("Duplicate transaction (unique index).");
                else
                    Toast("Error: " + ex.Message);
            }
        }

        private void UpdateTxn(long id, int shiftId, decimal amt)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
                    UPDATE dbo.CashTxn
                    SET ShiftId=@shift, TxnType=@type, Amount=@amt, Notes=@notes, RefTable=@reft, RefId=@refid
                    WHERE CashTxnId=@id;", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.Parameters.AddWithValue("@shift", shiftId);
                    cmd.Parameters.AddWithValue("@type", TxtTxnType.Text.Trim());
                    cmd.Parameters.AddWithValue("@amt", amt);
                    cmd.Parameters.AddWithValue("@notes", (object)(TxtNotes.Text ?? "").Trim() ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@reft", (object)(TxtRefTable.Text ?? "").Trim() ?? DBNull.Value);
                    object refIdObj;
                    int refIdVal;
                    if (int.TryParse(TxtRefId.Text, out refIdVal)) refIdObj = refIdVal; else refIdObj = DBNull.Value;
                    cmd.Parameters.AddWithValue("@refid", refIdObj);
                    cmd.ExecuteNonQuery();
                    Toast("Transaction updated.");
                }
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601)
                    Toast("Duplicate transaction (unique index).");
                else
                    Toast("Error: " + ex.Message);
            }
        }

        protected void BtnDelete_Click(object sender, EventArgs e)
        {
            long id;
            if (!long.TryParse(HfCashTxnId.Value, out id)) { Toast("Select a transaction first."); return; }

            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.CashTxn WHERE CashTxnId=@id", con))
                {
                    Db.EnsureOpen(con);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                    Toast("Transaction deleted.");
                    BtnNew_Click(null, null);
                    BindGrid();
                }
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547)
                    Toast("Cannot delete: referenced by other records.");
                else
                    Toast("Error: " + ex.Message);
            }
            JsRefresh();
        }
    }
}
