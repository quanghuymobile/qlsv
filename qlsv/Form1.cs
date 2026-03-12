using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace qlsv
{
    public partial class Form1 : Form
    {
        private readonly BindingList<Student> _students = new BindingList<Student>();
        private readonly BindingSource _bindingSource = new BindingSource();
        private StudentRepository _repo;
        private bool _dbReady;
        private string _selectedMaSv;

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            _repo = StudentRepository.FromConfig();
            _dbReady = _repo.CanConnect(out var err);
            if (!_dbReady)
            {
                MessageBox.Show("Không kết nối được database.\n\n" + err +
                                "\n\nHãy kiểm tra lại connection string 'QLSV' trong App.config.",
                    "Lỗi kết nối", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            LoadClasses();

            radNam.Checked = true;
            dtpNgaySinh.Value = new DateTime(2004, 1, 1);

            _bindingSource.DataSource = _students;
            dgvSinhVien.AutoGenerateColumns = false;
            dgvSinhVien.DataSource = _bindingSource;
            ConfigureGridColumns();

            ReloadStudents();
            UpdateButtons();
        }

        private void ConfigureGridColumns()
        {
            dgvSinhVien.Columns.Clear();

            dgvSinhVien.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(Student.MaSV),
                HeaderText = "Mã SV",
                Name = "colMaSV",
                FillWeight = 12
            });
            dgvSinhVien.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(Student.HoTen),
                HeaderText = "Họ tên",
                Name = "colHoTen",
                FillWeight = 18
            });
            dgvSinhVien.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(Student.NgaySinh),
                HeaderText = "Ngày sinh",
                Name = "colNgaySinh",
                FillWeight = 10,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy" }
            });
            dgvSinhVien.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(Student.GioiTinh),
                HeaderText = "Giới tính",
                Name = "colGioiTinh",
                FillWeight = 8
            });
            dgvSinhVien.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(Student.Lop),
                HeaderText = "Lớp",
                Name = "colLop",
                FillWeight = 8
            });
            dgvSinhVien.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(Student.SDT),
                HeaderText = "SĐT",
                Name = "colSDT",
                FillWeight = 10
            });
            dgvSinhVien.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(Student.DiaChi),
                HeaderText = "Địa chỉ",
                Name = "colDiaChi",
                FillWeight = 34
            });
        }

        private void btnMoi_Click(object sender, EventArgs e)
        {
            ClearInputs();
            dgvSinhVien.ClearSelection();
            UpdateButtons();
        }

        private void btnThem_Click(object sender, EventArgs e)
        {
            EnsureMainListBound();
            if (!_dbReady) return;
            if (!TryBuildStudentFromInputs(out var sv, out var error))
            {
                MessageBox.Show(error, "Thiếu/không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                _repo.AddStudent(sv);
                ReloadStudents(selectMaSv: sv.MaSV);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không thêm được sinh viên.\n\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSua_Click(object sender, EventArgs e)
        {
            EnsureMainListBound();
            if (!_dbReady) return;
            if (string.IsNullOrWhiteSpace(_selectedMaSv))
            {
                MessageBox.Show("Chọn 1 sinh viên trong danh sách để sửa.", "Chưa chọn", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!TryBuildStudentFromInputs(out var sv, out var error))
            {
                MessageBox.Show(error, "Thiếu/không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                _repo.UpdateStudent(_selectedMaSv, sv);
                _selectedMaSv = sv.MaSV;
                ReloadStudents(selectMaSv: sv.MaSV);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không sửa được sinh viên.\n\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnXoa_Click(object sender, EventArgs e)
        {
            EnsureMainListBound();
            if (!_dbReady) return;
            var selected = GetSelectedStudent();
            if (selected == null || string.IsNullOrWhiteSpace(selected.MaSV))
            {
                MessageBox.Show("Chọn 1 sinh viên trong danh sách để xóa.", "Chưa chọn", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var ok = MessageBox.Show($"Xóa sinh viên {selected.MaSV} - {selected.HoTen}?", "Xác nhận xóa",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ok != DialogResult.Yes) return;

            try
            {
                _repo.DeleteStudent(selected.MaSV);
                _selectedMaSv = null;
                ReloadStudents();
                ClearInputs();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không xóa được sinh viên.\n\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dgvSinhVien_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            var selected = GetSelectedStudent();
            if (selected == null) return;

            _selectedMaSv = selected.MaSV;
            txtMaSV.Text = selected.MaSV;
            txtHoTen.Text = selected.HoTen;
            dtpNgaySinh.Value = selected.NgaySinh == default(DateTime) ? DateTime.Today : selected.NgaySinh;
            radNam.Checked = string.Equals(selected.GioiTinh, "Nam", StringComparison.OrdinalIgnoreCase);
            radNu.Checked = string.Equals(selected.GioiTinh, "Nữ", StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(selected.GioiTinh, "Nu", StringComparison.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(selected.Lop))
            {
                try { cboLop.SelectedValue = selected.Lop; } catch { /* ignore */ }
                if (!string.Equals(GetSelectedLopValue(), selected.Lop, StringComparison.OrdinalIgnoreCase))
                    cboLop.Text = selected.Lop;
            }
            txtSDT.Text = selected.SDT;
            txtDiaChi.Text = selected.DiaChi;

            UpdateButtons();
        }

        private void btnTim_Click(object sender, EventArgs e) => ApplySearch();

        private void txtTim_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                ApplySearch();
            }
        }

        private void ApplySearch()
        {
            if (!_dbReady) return;
            var q = (txtTim.Text ?? "").Trim();
            if (q.Length == 0)
            {
                EnsureMainListBound();
                return;
            }
            try
            {
                var filtered = _repo.GetStudents(q);
                _bindingSource.DataSource = new BindingList<Student>(filtered);
                _bindingSource.ResetBindings(false);
                dgvSinhVien.ClearSelection();
                _selectedMaSv = null;
                UpdateButtons();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tìm được dữ liệu.\n\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Dữ liệu đang lưu trực tiếp vào database, không cần lưu file.", "Thông báo",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            // no-op (DB write-through)
        }

        private void btnQuanLyLop_Click(object sender, EventArgs e)
        {
            using (var f = new ClassForm())
            {
                f.ShowDialog(this);
            }

            // Refresh combobox lớp sau khi đóng form quản lý lớp
            try { LoadClasses(); } catch { /* ignore */ }
        }

        private void ClearInputs()
        {
            txtMaSV.Text = "";
            txtHoTen.Text = "";
            dtpNgaySinh.Value = new DateTime(2004, 1, 1);
            radNam.Checked = true;
            if (cboLop.Items.Count > 0) cboLop.SelectedIndex = 0;
            txtSDT.Text = "";
            txtDiaChi.Text = "";
            txtMaSV.Focus();
        }

        private bool TryBuildStudentFromInputs(out Student student, out string error)
        {
            student = null;
            error = null;

            var ma = (txtMaSV.Text ?? "").Trim();
            var ten = (txtHoTen.Text ?? "").Trim();
            var lop = GetSelectedLopValue();
            var sdt = (txtSDT.Text ?? "").Trim();
            var diaChi = (txtDiaChi.Text ?? "").Trim();
            var gioiTinh = radNu.Checked ? "Nữ" : "Nam";

            if (ma.Length == 0) { error = "Vui lòng nhập Mã SV."; return false; }
            if (ten.Length == 0) { error = "Vui lòng nhập Họ tên."; return false; }
            if (lop.Length == 0) { error = "Vui lòng chọn Lớp."; return false; }
            if (dtpNgaySinh.Value.Date > DateTime.Today) { error = "Ngày sinh không hợp lệ."; return false; }
            if (sdt.Length > 0 && !sdt.All(char.IsDigit)) { error = "SĐT chỉ nên chứa chữ số."; return false; }

            student = new Student
            {
                MaSV = ma,
                HoTen = ten,
                NgaySinh = dtpNgaySinh.Value.Date,
                GioiTinh = gioiTinh,
                Lop = lop,
                SDT = sdt,
                DiaChi = diaChi
            };
            return true;
        }

        private string GetSelectedLopValue()
        {
            // Khi ComboBox bind DataSource, SelectedItem không phải string.
            var v = cboLop.SelectedValue?.ToString();
            if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
            return (cboLop.Text ?? "").Trim();
        }

        private Student GetSelectedStudent()
        {
            if (dgvSinhVien.CurrentRow?.DataBoundItem is Student sv)
                return sv;
            return null;
        }

        private void SelectStudentInGrid(string maSv)
        {
            if (string.IsNullOrWhiteSpace(maSv)) return;

            foreach (DataGridViewRow row in dgvSinhVien.Rows)
            {
                if (row.DataBoundItem is Student sv &&
                    string.Equals(sv.MaSV, maSv, StringComparison.OrdinalIgnoreCase))
                {
                    row.Selected = true;
                    dgvSinhVien.CurrentCell = row.Cells[0];
                    dgvSinhVien.FirstDisplayedScrollingRowIndex = row.Index;
                    break;
                }
            }
        }

        private void UpdateButtons()
        {
            var hasSelection = GetSelectedStudent() != null;
            btnSua.Enabled = hasSelection;
            btnXoa.Enabled = hasSelection;
        }

        private void EnsureMainListBound()
        {
            if (!ReferenceEquals(_bindingSource.DataSource, _students))
            {
                txtTim.Text = "";
                _bindingSource.DataSource = _students;
                _bindingSource.ResetBindings(false);
                dgvSinhVien.ClearSelection();
                _selectedMaSv = null;
            }
        }

        private void LoadClasses()
        {
            cboLop.Items.Clear();
            try
            {
                if (_dbReady)
                {
                    var classes = _repo.GetClasses();
                    if (classes.Count > 0)
                    {
                        cboLop.DisplayMember = "Display";
                        cboLop.ValueMember = "Value";
                        cboLop.DataSource = classes
                            .Select(x => new { x.Value, x.Display })
                            .ToList();
                        return;
                    }
                }
            }
            catch
            {
                // fallback below
            }

            // fallback static (nếu bảng LopHoc không có)
            cboLop.Items.AddRange(new object[] { "CTK42", "CTK43", "CTK44", "CNTT1", "CNTT2", "KTPM1", "KTPM2" });
            if (cboLop.Items.Count > 0) cboLop.SelectedIndex = 0;
        }

        private void ReloadStudents(string selectMaSv = null)
        {
            _students.Clear();
            if (!_dbReady) return;

            try
            {
                foreach (var s in _repo.GetStudents())
                    _students.Add(s);
                _bindingSource.DataSource = _students;
                _bindingSource.ResetBindings(false);
                dgvSinhVien.ClearSelection();
                _selectedMaSv = null;

                if (!string.IsNullOrWhiteSpace(selectMaSv))
                    SelectStudentInGrid(selectMaSv);

                UpdateButtons();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được danh sách sinh viên.\n\n" + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
