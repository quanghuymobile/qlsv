using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace qlsv
{
    public class ClassRepository
    {
        private readonly string _connectionString;

        public ClassRepository(string connectionString)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        public static ClassRepository FromConfig()
        {
            var cs = ConfigurationManager.ConnectionStrings["QLSV"]?.ConnectionString;
            if (string.IsNullOrWhiteSpace(cs))
                throw new InvalidOperationException("Chưa cấu hình connection string 'QLSV' trong App.config.");
            return new ClassRepository(cs);
        }

        public bool CanConnect(out string error)
        {
            error = null;
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    return true;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public void EnsureClassSchema()
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new SqlCommand(@"
IF OBJECT_ID(N'dbo.LopHoc', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LopHoc
    (
        MaLop NVARCHAR(50) NOT NULL PRIMARY KEY,
        TenLop NVARCHAR(100) NOT NULL
    );
END
", conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public List<LopHoc> GetClasses(string query = null)
        {
            var list = new List<LopHoc>();
            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand())
            {
                cmd.Connection = conn;

                var sql = "SELECT MaLop, TenLop FROM dbo.LopHoc";
                if (!string.IsNullOrWhiteSpace(query))
                {
                    sql += " WHERE MaLop LIKE @q OR TenLop LIKE @q";
                    cmd.Parameters.AddWithValue("@q", "%" + query.Trim() + "%");
                }
                sql += " ORDER BY MaLop";
                cmd.CommandText = sql;

                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new LopHoc
                        {
                            MaLop = r["MaLop"]?.ToString() ?? "",
                            TenLop = r["TenLop"]?.ToString() ?? ""
                        });
                    }
                }
            }
            return list;
        }

        public void AddClass(LopHoc lop)
        {
            if (lop == null) throw new ArgumentNullException(nameof(lop));
            var sql = "INSERT INTO dbo.LopHoc (MaLop, TenLop) VALUES (@MaLop, @TenLop)";
            ExecNonQuery(sql, new[]
            {
                new SqlParameter("@MaLop", SqlDbType.NVarChar) { Value = (object)(lop.MaLop ?? "") },
                new SqlParameter("@TenLop", SqlDbType.NVarChar) { Value = (object)(lop.TenLop ?? "") }
            });
        }

        public void UpdateClass(string originalMaLop, LopHoc lop)
        {
            if (lop == null) throw new ArgumentNullException(nameof(lop));
            var sql = "UPDATE dbo.LopHoc SET MaLop = @MaLop, TenLop = @TenLop WHERE MaLop = @OriginalMaLop";
            ExecNonQuery(sql, new[]
            {
                new SqlParameter("@MaLop", SqlDbType.NVarChar) { Value = (object)(lop.MaLop ?? "") },
                new SqlParameter("@TenLop", SqlDbType.NVarChar) { Value = (object)(lop.TenLop ?? "") },
                new SqlParameter("@OriginalMaLop", SqlDbType.NVarChar) { Value = (object)(originalMaLop ?? "") },
            });
        }

        public void DeleteClass(string maLop)
        {
            var sql = "DELETE FROM dbo.LopHoc WHERE MaLop = @MaLop";
            ExecNonQuery(sql, new[]
            {
                new SqlParameter("@MaLop", SqlDbType.NVarChar) { Value = (object)(maLop ?? "") }
            });
        }

        private void ExecNonQuery(string sql, IEnumerable<SqlParameter> parameters)
        {
            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                if (parameters != null)
                    foreach (var p in parameters) cmd.Parameters.Add(p);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
    }
}

