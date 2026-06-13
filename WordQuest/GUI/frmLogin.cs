using Microsoft.Data.SqlClient;
using System;
using System.Windows.Forms;
using WordQuest.BUS;

namespace WordQuest.GUI
{
    public partial class frmLogin : Form
    {
        private readonly PlayerBUS _playerBUS = new();

        public frmLogin()
        {
            InitializeComponent();
            SetupUI();
        }

        private void SetupUI()
        {
            txtUsername.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                    btnStart_Click(null, EventArgs.Empty);
            };
        }

        private async void btnStart_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();

            if (username.ToLower() == "admin")
            {
                string inputPwd = PromptPassword();
                if (inputPwd != AppConfig.AdminPassword)
                {
                    lblError.Text = "❌ Sai mật khẩu Admin!";
                    return;
                }

                var frmTopics = new frmTopics(0, "Admin", true);
                frmTopics.Show();
                this.Hide();
                return;
            }

            if (string.IsNullOrEmpty(username))
            {
                lblError.Text = "⚠️ Vui lòng nhập tên của bạn!";
                txtUsername.Focus();
                return;
            }

            if (username.Length < 2)
            {
                lblError.Text = "⚠️ Tên phải có ít nhất 2 ký tự!";
                txtUsername.Focus();
                return;
            }

            try
            {
                int playerID = await Task.Run(() => _playerBUS.GetOrCreatePlayer(username));
                if (playerID > 0)
                {
                    // ── Cập nhật streak theo ngày ──────────────────────────────
                    var (newStreak, isNewDay) = await Task.Run(()
                        => _playerBUS.UpdateDayStreak(playerID));

                    if (isNewDay)
                    {
                        string streakMsg;
                        if (newStreak == 1)
                        {
                            streakMsg = "Streak của bạn đã bị reset vì bỏ lỡ hôm qua 😢\nHãy quay lại mỗi ngày để giữ streak nhé!";
                        }
                        else if (newStreak >= 7)
                        {
                            streakMsg = $"🔥 TUYỆT VỜI! Streak {newStreak} ngày liên tiếp!\nBạn đang trên đà rất tốt, tiếp tục nhé! 🏆";
                        }
                        else
                        {
                            streakMsg = $"🔥 Streak: {newStreak} ngày liên tiếp!\nChào mừng trở lại, {username}!";
                        }

                        MessageBox.Show(streakMsg, "Streak hôm nay",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    // ── Mở màn hình chính ─────────────────────────────────────

                    var frmTopics = new frmTopics(playerID, username);
                    frmTopics.Show();
                    this.Hide();
                }
                else
                {
                    lblError.Text = "❌ Không thể tạo/tìm người chơi!";
                }
            }
            catch (Exception ex)
            {
                lblError.Text = $"❌ Lỗi: {ex.Message}";
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            Application.Exit();
        }
        private string PromptPassword()
        {
            Form prompt = new Form()
            {
                Width = 300,
                Height = 160,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                Text = "Xác thực Admin",
                StartPosition = FormStartPosition.CenterScreen,
                MaximizeBox = false,
                MinimizeBox = false
            };
            Label textLabel = new Label() { Left = 20, Top = 20, Width = 250, Text = "Nhập mật khẩu Admin:" };
            TextBox textBox = new TextBox() { Left = 20, Top = 50, Width = 240, UseSystemPasswordChar = true };
            Button confirmation = new Button() { Text = "Xác nhận", Left = 160, Width = 100, Top = 80, DialogResult = DialogResult.OK };
            
            prompt.Controls.Add(textBox);
            prompt.Controls.Add(confirmation);
            prompt.Controls.Add(textLabel);
            prompt.AcceptButton = confirmation;

            return prompt.ShowDialog() == DialogResult.OK ? textBox.Text : "";
        }
    }
}