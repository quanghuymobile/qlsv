using System;
using System.Windows.Forms;

namespace qlsv
{
    public partial class LoginForm : Form
    {
        private readonly AuthRepository _auth;

        public LoginForm()
        {
            InitializeComponent();
            _auth = AuthRepository.FromConfig();
        }

        private void LoginForm_Load(object sender, EventArgs e)
        {
            try
            {
                _auth.EnsureAuthSchemaAndSeed();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không chuẩn bị được bảng tài khoản trong database.\n\n" + ex.Message,
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void chkShow_CheckedChanged(object sender, EventArgs e)
        {
            txtPass.UseSystemPasswordChar = !chkShow.Checked;
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            var user = (txtUser.Text ?? "").Trim();
            var pass = (txtPass.Text ?? "");

            if (user.Length == 0)
            {
                MessageBox.Show("Nhập tài khoản.", "Thiếu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtUser.Focus();
                return;
            }
            if (pass.Length == 0)
            {
                MessageBox.Show("Nhập mật khẩu.", "Thiếu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPass.Focus();
                return;
            }

            try
            {
                if (_auth.Validate(user, pass))
                {
                    DialogResult = DialogResult.OK;
                    Close();
                    return;
                }

                MessageBox.Show("Sai tài khoản hoặc mật khẩu.", "Không đúng", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPass.Focus();
                txtPass.SelectAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không đăng nhập được.\n\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void txtPass_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                btnLogin.PerformClick();
            }
        }
    }
}

