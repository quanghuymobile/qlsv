using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace qlsv
{
    public class StudentRepository
    {
        private readonly string _connectionString;

        public StudentRepository(string connectionString)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        public static StudentRepository FromConfig()
        {
            var cs = ConfigurationManager.ConnectionStrings["QLSV"]?.ConnectionString;
            if (string.IsNullOrWhiteSpace(cs))
                throw new InvalidOperationException("Chưa cấu hình connection string 'QLSV' trong App.config.");
            return new StudentRepository(cs);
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

        public List<(string Value, string Display)> GetClasses()
        {
            // Try LopHoc: prefer MaLop/ TenLop if exist
            var cols = GetColumns("LopHoc");
            if (cols.Count == 0) return new List<(string, string)>();

            var maCol = Pick(cols, "MaLop", "MaLớp", "Ma_Lop", "Lop", "Ma");
            var tenCol = Pick(cols, "TenLop", "TênLop", "Ten_Lop", "Ten", "Lop");

            if (maCol == null) return new List<(string, string)>();

            var sql = tenCol == null
                ? $"SELECT [{maCol}] FROM [LopHoc] ORDER BY [{maCol}]"
                : $"SELECT [{maCol}], [{tenCol}] FROM [LopHoc] ORDER BY [{maCol}]";

            var list = new List<(string, string)>();
            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        var value = r[0]?.ToString() ?? "";
                        var display = tenCol == null ? value : (r[1]?.ToString() ?? value);
                        if (value.Length > 0)
                            list.Add((value, display));
                    }
                }
            }
            return list;
        }

        public List<Student> GetStudents(string query = null)
        {
            var cols = GetColumns("SinhVien");
            if (cols.Count == 0) throw new InvalidOperationException("Không tìm thấy bảng SinhVien.");

            var maCol = Require(cols, "MaSV", "MaSv", "Ma_SV", "MASV");
            var tenCol = Pick(cols, "HoTen", "HọTen", "TenSV", "Ten", "Ho_Ten");
            var nsCol = Pick(cols, "NgaySinh", "NgàySinh", "BirthDate", "Ngay_Sinh");
            var gtCol = Pick(cols, "GioiTinh", "GiớiTinh", "Gender", "Gioi_Tinh");
            var lopCol = Pick(cols, "MaLop", "MaLớp", "Lop", "Ma_Lop");
            var sdtCol = Pick(cols, "SDT", "SoDienThoai", "DienThoai", "Phone", "SoDT");
            var dcCol = Pick(cols, "DiaChi", "ĐịaChi", "Address", "Dia_Chi");

            var selectParts = new List<string> { $"[{maCol}] AS MaSV" };
            if (tenCol != null) selectParts.Add($"[{tenCol}] AS HoTen");
            if (nsCol != null) selectParts.Add($"[{nsCol}] AS NgaySinh");
            if (gtCol != null) selectParts.Add($"[{gtCol}] AS GioiTinh");
            if (lopCol != null) selectParts.Add($"[{lopCol}] AS Lop");
            if (sdtCol != null) selectParts.Add($"[{sdtCol}] AS SDT");
            if (dcCol != null) selectParts.Add($"[{dcCol}] AS DiaChi");

            var sql = $"SELECT {string.Join(", ", selectParts)} FROM [SinhVien]";

            var where = "";
            if (!string.IsNullOrWhiteSpace(query))
            {
                query = query.Trim();
                if (tenCol != null)
                    where = $" WHERE [{maCol}] LIKE @q OR [{tenCol}] LIKE @q";
                else
                    where = $" WHERE [{maCol}] LIKE @q";
            }

            sql += where + $" ORDER BY [{maCol}]";

            var list = new List<Student>();
            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                if (!string.IsNullOrWhiteSpace(query))
                    cmd.Parameters.AddWithValue("@q", "%" + query + "%");

                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        var s = new Student
                        {
                            MaSV = r["MaSV"]?.ToString(),
                            HoTen = r.ColumnsContains("HoTen") ? r["HoTen"]?.ToString() : "",
                            GioiTinh = r.ColumnsContains("GioiTinh") ? r["GioiTinh"]?.ToString() : "",
                            Lop = r.ColumnsContains("Lop") ? r["Lop"]?.ToString() : "",
                            SDT = r.ColumnsContains("SDT") ? r["SDT"]?.ToString() : "",
                            DiaChi = r.ColumnsContains("DiaChi") ? r["DiaChi"]?.ToString() : ""
                        };

                        if (r.ColumnsContains("NgaySinh") && r["NgaySinh"] != DBNull.Value)
                        {
                            if (r["NgaySinh"] is DateTime dt) s.NgaySinh = dt.Date;
                            else if (DateTime.TryParse(r["NgaySinh"].ToString(), out var dt2)) s.NgaySinh = dt2.Date;
                        }
                        else
                        {
                            s.NgaySinh = default(DateTime);
                        }

                        list.Add(s);
                    }
                }
            }
            return list;
        }

        public void AddStudent(Student s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            var cols = GetColumns("SinhVien");
            var maCol = Require(cols, "MaSV", "MaSv", "Ma_SV", "MASV");

            var tenCol = Pick(cols, "HoTen", "HọTen", "TenSV", "Ten", "Ho_Ten");
            var nsCol = Pick(cols, "NgaySinh", "NgàySinh", "BirthDate", "Ngay_Sinh");
            var gtCol = Pick(cols, "GioiTinh", "GiớiTinh", "Gender", "Gioi_Tinh");
            var lopCol = Pick(cols, "MaLop", "MaLớp", "Lop", "Ma_Lop");
            var sdtCol = Pick(cols, "SDT", "SoDienThoai", "DienThoai", "Phone", "SoDT");
            var dcCol = Pick(cols, "DiaChi", "ĐịaChi", "Address", "Dia_Chi");

            var insertCols = new List<string> { $"[{maCol}]" };
            var insertVals = new List<string> { "@MaSV" };
            var p = new List<SqlParameter> { new SqlParameter("@MaSV", SqlDbType.NVarChar) { Value = (object)(s.MaSV ?? "") } };

            if (tenCol != null) { insertCols.Add($"[{tenCol}]"); insertVals.Add("@HoTen"); p.Add(new SqlParameter("@HoTen", SqlDbType.NVarChar) { Value = (object)(s.HoTen ?? "") }); }
            if (nsCol != null) { insertCols.Add($"[{nsCol}]"); insertVals.Add("@NgaySinh"); p.Add(new SqlParameter("@NgaySinh", SqlDbType.DateTime) { Value = s.NgaySinh == default(DateTime) ? (object)DBNull.Value : s.NgaySinh }); }
            if (gtCol != null) { insertCols.Add($"[{gtCol}]"); insertVals.Add("@GioiTinh"); p.Add(new SqlParameter("@GioiTinh", SqlDbType.NVarChar) { Value = (object)(s.GioiTinh ?? "") }); }
            if (lopCol != null) { insertCols.Add($"[{lopCol}]"); insertVals.Add("@Lop"); p.Add(new SqlParameter("@Lop", SqlDbType.NVarChar) { Value = (object)(s.Lop ?? "") }); }
            if (sdtCol != null) { insertCols.Add($"[{sdtCol}]"); insertVals.Add("@SDT"); p.Add(new SqlParameter("@SDT", SqlDbType.NVarChar) { Value = (object)(s.SDT ?? "") }); }
            if (dcCol != null) { insertCols.Add($"[{dcCol}]"); insertVals.Add("@DiaChi"); p.Add(new SqlParameter("@DiaChi", SqlDbType.NVarChar) { Value = (object)(s.DiaChi ?? "") }); }

            var sql = $"INSERT INTO [SinhVien] ({string.Join(", ", insertCols)}) VALUES ({string.Join(", ", insertVals)})";
            ExecNonQuery(sql, p);
        }

        public void UpdateStudent(string originalMaSv, Student s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            var cols = GetColumns("SinhVien");
            var maCol = Require(cols, "MaSV", "MaSv", "Ma_SV", "MASV");

            var tenCol = Pick(cols, "HoTen", "HọTen", "TenSV", "Ten", "Ho_Ten");
            var nsCol = Pick(cols, "NgaySinh", "NgàySinh", "BirthDate", "Ngay_Sinh");
            var gtCol = Pick(cols, "GioiTinh", "GiớiTinh", "Gender", "Gioi_Tinh");
            var lopCol = Pick(cols, "MaLop", "MaLớp", "Lop", "Ma_Lop");
            var sdtCol = Pick(cols, "SDT", "SoDienThoai", "DienThoai", "Phone", "SoDT");
            var dcCol = Pick(cols, "DiaChi", "ĐịaChi", "Address", "Dia_Chi");

            var sets = new List<string> { $"[{maCol}] = @MaSV" };
            var p = new List<SqlParameter>
            {
                new SqlParameter("@MaSV", SqlDbType.NVarChar) { Value = (object)(s.MaSV ?? "") },
                new SqlParameter("@OriginalMaSV", SqlDbType.NVarChar) { Value = (object)(originalMaSv ?? "") },
            };

            if (tenCol != null) { sets.Add($"[{tenCol}] = @HoTen"); p.Add(new SqlParameter("@HoTen", SqlDbType.NVarChar) { Value = (object)(s.HoTen ?? "") }); }
            if (nsCol != null) { sets.Add($"[{nsCol}] = @NgaySinh"); p.Add(new SqlParameter("@NgaySinh", SqlDbType.DateTime) { Value = s.NgaySinh == default(DateTime) ? (object)DBNull.Value : s.NgaySinh }); }
            if (gtCol != null) { sets.Add($"[{gtCol}] = @GioiTinh"); p.Add(new SqlParameter("@GioiTinh", SqlDbType.NVarChar) { Value = (object)(s.GioiTinh ?? "") }); }
            if (lopCol != null) { sets.Add($"[{lopCol}] = @Lop"); p.Add(new SqlParameter("@Lop", SqlDbType.NVarChar) { Value = (object)(s.Lop ?? "") }); }
            if (sdtCol != null) { sets.Add($"[{sdtCol}] = @SDT"); p.Add(new SqlParameter("@SDT", SqlDbType.NVarChar) { Value = (object)(s.SDT ?? "") }); }
            if (dcCol != null) { sets.Add($"[{dcCol}] = @DiaChi"); p.Add(new SqlParameter("@DiaChi", SqlDbType.NVarChar) { Value = (object)(s.DiaChi ?? "") }); }

            var sql = $"UPDATE [SinhVien] SET {string.Join(", ", sets)} WHERE [{maCol}] = @OriginalMaSV";
            ExecNonQuery(sql, p);
        }

        public void DeleteStudent(string maSv)
        {
            var cols = GetColumns("SinhVien");
            var maCol = Require(cols, "MaSV", "MaSv", "Ma_SV", "MASV");
            var sql = $"DELETE FROM [SinhVien] WHERE [{maCol}] = @MaSV";
            ExecNonQuery(sql, new[] { new SqlParameter("@MaSV", SqlDbType.NVarChar) { Value = (object)(maSv ?? "") } });
        }

        private void ExecNonQuery(string sql, IEnumerable<SqlParameter> parameters)
        {
            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                if (parameters != null) cmd.Parameters.AddRange(parameters.ToArray());
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        private HashSet<string> GetColumns(string tableName)
        {
            var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                using (var cmd = new SqlCommand(
                    "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = @t",
                    conn))
                {
                    cmd.Parameters.AddWithValue("@t", tableName);
                    conn.Open();
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            var c = r[0]?.ToString();
                            if (!string.IsNullOrWhiteSpace(c)) cols.Add(c);
                        }
                    }
                }
            }
            catch
            {
                // swallow: caller will handle missing table/cols
            }
            return cols;
        }

        private static string Pick(HashSet<string> cols, params string[] candidates)
        {
            foreach (var c in candidates)
                if (!string.IsNullOrWhiteSpace(c) && cols.Contains(c))
                    return c;
            return null;
        }

        private static string Require(HashSet<string> cols, params string[] candidates)
        {
            var c = Pick(cols, candidates);
            if (c == null) throw new InvalidOperationException("Không xác định được cột khóa (Mã SV) trong bảng SinhVien.");
            return c;
        }
    }

    public class AuthRepository
    {
        private readonly string _connectionString;

        public AuthRepository(string connectionString)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        public static AuthRepository FromConfig()
        {
            var cs = ConfigurationManager.ConnectionStrings["QLSV"]?.ConnectionString;
            if (string.IsNullOrWhiteSpace(cs))
                throw new InvalidOperationException("Chưa cấu hình connection string 'QLSV' trong App.config.");
            return new AuthRepository(cs);
        }

        public void EnsureAuthSchemaAndSeed()
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                using (var cmd = new SqlCommand(@"
IF OBJECT_ID(N'dbo.TaiKhoan', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TaiKhoan
    (
        Username NVARCHAR(50) NOT NULL PRIMARY KEY,
        PasswordHash NVARCHAR(128) NOT NULL
    );
END
", conn))
                {
                    cmd.ExecuteNonQuery();
                }

                using (var cmd = new SqlCommand("SELECT COUNT(1) FROM dbo.TaiKhoan WHERE Username = @u", conn))
                {
                    cmd.Parameters.AddWithValue("@u", "admin");
                    var exists = Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                    if (!exists)
                    {
                        using (var ins = new SqlCommand("INSERT INTO dbo.TaiKhoan (Username, PasswordHash) VALUES (@u, @h)", conn))
                        {
                            ins.Parameters.AddWithValue("@u", "admin");
                            ins.Parameters.AddWithValue("@h", PasswordHasher.Hash("123"));
                            ins.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        public bool Validate(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || password == null) return false;

            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand("SELECT PasswordHash FROM dbo.TaiKhoan WHERE Username = @u", conn))
            {
                cmd.Parameters.AddWithValue("@u", username.Trim());
                conn.Open();
                var hash = cmd.ExecuteScalar() as string;
                if (string.IsNullOrWhiteSpace(hash)) return false;
                return PasswordHasher.Verify(password, hash);
            }
        }
    }

    internal static class DataReaderExtensions
    {
        public static bool ColumnsContains(this IDataRecord r, string name)
        {
            for (var i = 0; i < r.FieldCount; i++)
                if (string.Equals(r.GetName(i), name, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }
    }

    internal static class PasswordHasher
    {
        public static string Hash(string password)
        {
            // SHA256 hex (đủ cho bài tập cơ bản; production nên dùng bcrypt/argon2)
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var bytes = System.Text.Encoding.UTF8.GetBytes(password ?? "");
                var hash = sha.ComputeHash(bytes);
                var sb = new System.Text.StringBuilder(hash.Length * 2);
                for (var i = 0; i < hash.Length; i++)
                    sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        public static bool Verify(string password, string expectedHash)
        {
            var h = Hash(password);
            return string.Equals(h, expectedHash, StringComparison.OrdinalIgnoreCase);
        }
    }
}

