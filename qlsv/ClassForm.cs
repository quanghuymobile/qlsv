using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace qlsv
{
    public partial class ClassForm : Form
    {
        private readonly BindingList<LopHoc> _classes = new BindingList<LopHoc>();
        private readonly BindingSource _bindingSource = new BindingSource();
        private ClassRepository _repo;
        private bool _dbReady;
        private string _selectedMaLop;

        public ClassForm()
        {
            InitializeComponent();
        }

        private void ClassForm_Load(object sender, EventArgs e)
        {
            _repo = ClassRepository.FromConfig();
            _dbReady = _repo.CanConnect(out var err);
            if (!_dbReady)
            {
                MessageBox.Show("Không kết nối được database.\n\n" + err +
                                "\n\nHãy kiểm tra lại connection string 'QLSV' trong App.config.",
                    "Lỗi kết nối", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            else
            {
                try { _repo.EnsureClassSchema(); }
                catch (Exception ex)
                {
                    _dbReady = false;
                    MessageBox.Show("Không chuẩn bị được bảng LopHoc trong database.\n\n" + ex.Message,
                        "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

            _bindingSource.DataSource = _classes;
            dgvLop.AutoGenerateColumns = false;
            dgvLop.DataSource = _bindingSource;
            ConfigureGridColumns();

            ReloadClasses();
            UpdateButtons();
        }

        private void ConfigureGridColumns()
        {
            dgvLop.Columns.Clear();
            dgvLop.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(LopHoc.MaLop),
                HeaderText = "Mã lớp",
                Name = "colMaLop",
                FillWeight = 25
            });
            dgvLop.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = nameof(LopHoc.TenLop),
                HeaderText = "Tên lớp",
                Name = "colTenLop",
                FillWeight = 75
            });
        }

        private void btnMoi_Click(object sender, EventArgs e)
        {
            ClearInputs();
            dgvLop.ClearSelection();
            _selectedMaLop = null;
            EnsureMainListBound();
            UpdateButtons();
        }

        private void btnThem_Click(object sender, EventArgs e)
        {
            EnsureMainListBound();
            if (!_dbReady) return;
            if (!TryBuildClassFromInputs(out var lop, out var error))
            {
                MessageBox.Show(error, "Thiếu/không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                _repo.AddClass(lop);
                ReloadClasses(selectMaLop: lop.MaLop);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không thêm được lớp.\n\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSua_Click(object sender, EventArgs e)
        {
            EnsureMainListBound();
            if (!_dbReady) return;
            if (string.IsNullOrWhiteSpace(_selectedMaLop))
            {
                MessageBox.Show("Chọn 1 lớp trong danh sách để sửa.", "Chưa chọn", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!TryBuildClassFromInputs(out var lop, out var error))
            {
                MessageBox.Show(error, "Thiếu/không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                _repo.UpdateClass(_selectedMaLop, lop);
                _selectedMaLop = lop.MaLop;
                ReloadClasses(selectMaLop: lop.MaLop);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không sửa được lớp.\n\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnXoa_Click(object sender, EventArgs e)
        {
            EnsureMainListBound();
            if (!_dbReady) return;
            var selected = GetSelectedClass();
            if (selected == null || string.IsNullOrWhiteSpace(selected.MaLop))
            {
                MessageBox.Show("Chọn 1 lớp trong danh sách để xóa.", "Chưa chọn", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var ok = MessageBox.Show($"Xóa lớp {selected.MaLop} - {selected.TenLop}?", "Xác nhận xóa",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ok != DialogResult.Yes) return;

            try
            {
                _repo.DeleteClass(selected.MaLop);
                _selectedMaLop = null;
                ReloadClasses();
                ClearInputs();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không xóa được lớp.\n\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dgvLop_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            var selected = GetSelectedClass();
            if (selected == null) return;

            _selectedMaLop = selected.MaLop;
            txtMaLop.Text = selected.MaLop;
            txtTenLop.Text = selected.TenLop;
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
                var filtered = _repo.GetClasses(q);
                _bindingSource.DataSource = new BindingList<LopHoc>(filtered);
                _bindingSource.ResetBindings(false);
                dgvLop.ClearSelection();
                _selectedMaLop = null;
                UpdateButtons();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tìm được dữ liệu.\n\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ReloadClasses(string selectMaLop = null)
        {
            _classes.Clear();
            if (!_dbReady) return;

            try
            {
                foreach (var c in _repo.GetClasses())
                    _classes.Add(c);

                _bindingSource.DataSource = _classes;
                _bindingSource.ResetBindings(false);
                dgvLop.ClearSelection();
                _selectedMaLop = null;

                if (!string.IsNullOrWhiteSpace(selectMaLop))
                    SelectClassInGrid(selectMaLop);

                UpdateButtons();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được danh sách lớp.\n\n" + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SelectClassInGrid(string maLop)
        {
            if (string.IsNullOrWhiteSpace(maLop)) return;

            foreach (DataGridViewRow row in dgvLop.Rows)
            {
                if (row.DataBoundItem is LopHoc c &&
                    string.Equals(c.MaLop, maLop, StringComparison.OrdinalIgnoreCase))
                {
                    row.Selected = true;
                    dgvLop.CurrentCell = row.Cells[0];
                    dgvLop.FirstDisplayedScrollingRowIndex = row.Index;
                    break;
                }
            }
        }

        private void ClearInputs()
        {
            txtMaLop.Text = "";
            txtTenLop.Text = "";
            txtMaLop.Focus();
        }

        private bool TryBuildClassFromInputs(out LopHoc lop, out string error)
        {
            lop = null;
            error = null;

            var ma = (txtMaLop.Text ?? "").Trim();
            var ten = (txtTenLop.Text ?? "").Trim();

            if (ma.Length == 0) { error = "Vui lòng nhập Mã lớp."; return false; }
            if (ten.Length == 0) { error = "Vui lòng nhập Tên lớp."; return false; }

            lop = new LopHoc { MaLop = ma, TenLop = ten };
            return true;
        }

        private LopHoc GetSelectedClass()
        {
            if (dgvLop.CurrentRow?.DataBoundItem is LopHoc c)
                return c;
            return null;
        }

        private void UpdateButtons()
        {
            var hasSelection = GetSelectedClass() != null;
            btnSua.Enabled = hasSelection;
            btnXoa.Enabled = hasSelection;
        }

        private void EnsureMainListBound()
        {
            if (!ReferenceEquals(_bindingSource.DataSource, _classes))
            {
                txtTim.Text = "";
                _bindingSource.DataSource = _classes;
                _bindingSource.ResetBindings(false);
                dgvLop.ClearSelection();
                _selectedMaLop = null;
            }
        }
    }
}

