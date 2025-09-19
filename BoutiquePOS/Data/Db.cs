using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace BoutiquePOS.Data
{
    public static class Db
    {
        public static SqlConnection GetConnection()
        {
            var cs = ConfigurationManager.ConnectionStrings["PosDb"]?.ConnectionString;
            if (string.IsNullOrWhiteSpace(cs))
                throw new InvalidOperationException("Missing connection string 'PosDb'.");
            var conn = new SqlConnection(cs);
            conn.Open();
            return conn;
        }
        public static void EnsureOpen(SqlConnection con)
        {
            if (con.State != ConnectionState.Open)
               Db.EnsureOpen(con);
        }
        public static SqlCommand Proc(SqlConnection conn, string procName)
        {
            var cmd = new SqlCommand(procName, conn);
            cmd.CommandType = CommandType.StoredProcedure;
            return cmd;
        }
    }
}