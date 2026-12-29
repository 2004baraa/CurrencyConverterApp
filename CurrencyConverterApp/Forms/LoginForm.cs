using System;
using System.Drawing;
using System.Windows.Forms;

namespace CurrencyConverterApp.Forms
{
    public partial class LoginForm : Form
    {
        private TextBox txtUsername;
        private TextBox txtPassword;
        private Button btnLogin;
        private Label lblStatus;

        public LoginForm()
        {
            InitializeComponent();
            BuildUi();
        }

        private void BuildUi()
        {
            Text = "تسجيل الدخول - محول العملات";
            Size = new Size(420, 290);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = new Font("Segoe UI", 10F);

            var lblTitle = new Label
            {
                Text = "تطبيق محول العملات (Offline)",
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(95, 20)
            };

            var lblUser = new Label
            {
                Text = "اسم المستخدم:",
                Location = new Point(270, 75),
                AutoSize = true
            };

            txtUsername = new TextBox
            {
                Location = new Point(60, 72),
                Size = new Size(195, 28)
            };

            var lblPass = new Label
            {
                Text = "كلمة المرور:",
                Location = new Point(270, 120),
                AutoSize = true
            };

            txtPassword = new TextBox
            {
                Location = new Point(60, 117),
                Size = new Size(195, 28),
                UseSystemPasswordChar = true
            };

            btnLogin = new Button
            {
                Text = "دخول",
                Location = new Point(120, 165),
                Size = new Size(170, 38),
                BackColor = Color.FromArgb(33, 150, 243),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnLogin.Click += BtnLogin_Click;

            lblStatus = new Label
            {
                Text = "الحساب الافتراضي: Admin / 123",
                ForeColor = Color.DimGray,
                AutoSize = true,
                Location = new Point(105, 215)
            };

            Controls.AddRange(new Control[] { lblTitle, lblUser, txtUsername, lblPass, txtPassword, btnLogin, lblStatus });
            AcceptButton = btnLogin;
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            string user = txtUsername.Text.Trim();
            string pass = txtPassword.Text;

            if (user == "Admin" && pass == "123")
            {
                Hide();
                using (var mainForm = new MainForm())
                {
                    mainForm.ShowDialog();
                }
                Close();
            }
            else
            {
                lblStatus.ForeColor = Color.Crimson;
                lblStatus.Text = "بيانات الدخول غير صحيحة. جرّبي Admin / 123";
            }
        }
    }
}