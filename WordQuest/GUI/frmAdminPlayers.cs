using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using WordQuest.BUS;
using WordQuest.DTO;

namespace WordQuest.GUI
{
    public partial class frmAdminPlayers : Form
    {
        private readonly Form _topics;
        private readonly PlayerBUS _playerBUS = new();
        private readonly ScoreHistoryBUS _scoreBUS = new();
        private readonly PlayerProgressBUS _progressBUS = new();

        private int _selectedPlayerID = -1;
        private string _selectedUsername = "";
        private bool _showingProgress = true;

        public frmAdminPlayers(Form topics)
        {
            InitializeComponent();
            _topics = topics;
        }

        private async void frmAdminPlayers_Load(object sender, EventArgs e)
        {
            SetupUI();
            await LoadPlayers();
            await LoadStats();
        }

        private void SetupUI()
        {
            this.StartPosition = FormStartPosition.CenterScreen;

            dgvPlayers.CellClick += DgvPlayers_CellClick;
            btnBack.Click += BtnBack_Click;
            btnTabProgress.Click += BtnTabProgress_Click;
            btnTabHistory.Click += BtnTabHistory_Click;
            btnResetPP.Click += BtnResetPP_Click;
            btnResetSH.Click += BtnResetSH_Click;
            btnResetAll.Click += BtnResetAll_Click;

            SetupDataGridView();
        }

        private void SetupDataGridView()
        {
            dgvPlayers.EnableHeadersVisualStyles = false;

            // ── Thêm Context Menu để Xuất CSV ──────────────────────────────
            var playerMenu = new ContextMenuStrip();
            playerMenu.Items.Add("📥 Xuất danh sách người chơi (CSV)", null, (s, e) => ExportToCSV(dgvPlayers, "Players_Report.csv"));
            dgvPlayers.ContextMenuStrip = playerMenu;

            var detailMenu = new ContextMenuStrip();
            detailMenu.Items.Add("📥 Xuất chi tiết tiến độ/lịch sử (CSV)", null, (s, e) =>
            {
                string type = _showingProgress ? "Progress" : "History";
                ExportToCSV(dgvDetail, $"Player_{_selectedUsername}_{type}.csv");
            });
            dgvDetail.ContextMenuStrip = detailMenu;
        }

        private void ExportToCSV(DataGridView dgv, string defaultFileName)
        {
            if (dgv.Rows.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu để xuất!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var sfd = new SaveFileDialog();
            sfd.Filter = "CSV files (*.csv)|*.csv";
            sfd.FileName = defaultFileName;
            if (sfd.ShowDialog() != DialogResult.OK) return;

            try
            {
                var sb = new System.Text.StringBuilder();

                // Lấy header
                var headers = dgv.Columns.Cast<DataGridViewColumn>()
                    .Where(c => c.Visible && c.Name != "colDeletePlayer")
                    .Select(c => $"\"{c.HeaderText}\"");
                sb.AppendLine(string.Join(",", headers));

                // Lấy data
                foreach (DataGridViewRow row in dgv.Rows)
                {
                    if (row.IsNewRow) continue;
                    var cells = dgv.Columns.Cast<DataGridViewColumn>()
                        .Where(c => c.Visible && c.Name != "colDeletePlayer")
                        .Select(c =>
                        {
                            string val = row.Cells[c.Index].Value?.ToString() ?? "";
                            return $"\"{val.Replace("\"", "\"\"")}\""; // Thoát nháy kép
                        });
                    sb.AppendLine(string.Join(",", cells));
                }

                System.IO.File.WriteAllText(sfd.FileName, sb.ToString(), System.Text.Encoding.UTF8);
                MessageBox.Show("Xuất file CSV thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi xuất file: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task LoadPlayers()
        {
            try
            {
                var dt = await Task.Run(() => _playerBUS.GetAllPlayers());

                dgvPlayers.Rows.Clear();

                foreach (DataRow row in dt.Rows)
                {
                    string lastPlayed = row["LastPlayed"] == DBNull.Value ? "--"
                        : Convert.ToDateTime(row["LastPlayed"]).ToString("dd/MM/yyyy");
                    string createdAt = row["CreatedAt"] == DBNull.Value ? "--"
                        : Convert.ToDateTime(row["CreatedAt"]).ToString("dd/MM/yyyy");

                    dgvPlayers.Rows.Add(
                        row["PlayerID"],
                        row["Username"],
                        row["TotalScore"],
                        row["TotalStars"],
                        $"{row["DayStreak"]} ngày",
                        lastPlayed,
                        createdAt,
                        "🗑 Xóa"
                    );
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi load người chơi: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task LoadStats()
        {
            try
            {
                int totalPlayers = await Task.Run(() => _playerBUS.GetTotalPlayers());
                int topScore = await Task.Run(() => _playerBUS.GetTopScore());
                int topStreak = await Task.Run(() => _playerBUS.GetTopStreak());
                int totalGames = await Task.Run(() => _scoreBUS.GetTotalGames());

                lblTotalPlayers.Text = totalPlayers.ToString();
                lblTotalGames.Text = totalGames.ToString();
                lblTopScore.Text = topScore.ToString();
                lblTopStreak.Text = $"{topStreak} ngày";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi load thống kê: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DgvPlayers_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            if (dgvPlayers.Columns[e.ColumnIndex].Name == "colDeletePlayer")
            {
                int id = Convert.ToInt32(dgvPlayers.Rows[e.RowIndex].Cells["colPlayerID"].Value);
                string name = dgvPlayers.Rows[e.RowIndex].Cells["colUsername"].Value?.ToString() ?? "";
                DeletePlayer(id, name);
                return;
            }

            _selectedPlayerID = Convert.ToInt32(dgvPlayers.Rows[e.RowIndex].Cells["colPlayerID"].Value);
            _selectedUsername = dgvPlayers.Rows[e.RowIndex].Cells["colUsername"].Value?.ToString() ?? "";
            lblSelectedPlayer.Text = $"Thông tin người chơi: {_selectedUsername}";

            dgvPlayers.ClearSelection();
            dgvPlayers.Rows[e.RowIndex].Selected = true;

            if (_showingProgress)
                LoadProgress();
            else
                LoadHistory();
        }

        private async void LoadProgress()
        {
            if (_selectedPlayerID < 0)
            {
                MessageBox.Show("Vui lòng chọn người chơi!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var dt = await Task.Run(() => _progressBUS.GetAllPlayerProgress(_selectedPlayerID));

                colD1.HeaderText = "Chủ đề";
                colD2.HeaderText = "Màn";
                colD3.HeaderText = "Sao";
                colD4.HeaderText = "Điểm cao nhất";
                colD5.HeaderText = "Hoàn thành";
                colD6.HeaderText = "Ngày hoàn thành";

                dgvDetail.Rows.Clear();

                foreach (DataRow row in dt.Rows)
                {
                    bool done = Convert.ToBoolean(row["IsCompleted"]);
                    string completedAt = (!done || row["CompletedAt"] == DBNull.Value) ? "--"
                        : Convert.ToDateTime(row["CompletedAt"]).ToString("dd/MM/yyyy");
                    string stars = new string('★', Convert.ToInt32(row["Stars"]))
                                 + new string('☆', 3 - Convert.ToInt32(row["Stars"]));

                    int idx = dgvDetail.Rows.Add(
                        row["TopicName"],
                        "Màn " + row["LevelNum"],
                        stars,
                        row["BestScore"],
                        done ? "✅ Xong" : "❌ Chưa",
                        completedAt
                    );

                    dgvDetail.Rows[idx].Cells["colD5"].Style.ForeColor = done
                        ? Color.FromArgb(27, 94, 32) : Color.FromArgb(183, 28, 28);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi load tiến độ: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void LoadHistory()
        {
            if (_selectedPlayerID < 0)
            {
                MessageBox.Show("Vui lòng chọn người chơi!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var dt = await Task.Run(() => _scoreBUS.GetScoreHistoryByPlayer(_selectedPlayerID));

                colD1.HeaderText = "Chủ đề";
                colD2.HeaderText = "Màn";
                colD3.HeaderText = "Điểm";
                colD4.HeaderText = "Sao";
                colD5.HeaderText = "Thời gian (s)";
                colD6.HeaderText = "Ngày chơi";

                dgvDetail.Rows.Clear();

                foreach (DataRow row in dt.Rows)
                {
                    string playedAt = row["PlayedAt"] == DBNull.Value ? "--"
                        : Convert.ToDateTime(row["PlayedAt"]).ToString("dd/MM/yyyy HH:mm");
                    string stars = new string('★', Convert.ToInt32(row["Stars"]))
                                 + new string('☆', 3 - Convert.ToInt32(row["Stars"]));

                    dgvDetail.Rows.Add(
                        row["TopicName"],
                        "Màn " + row["LevelNum"],
                        row["Score"],
                        stars,
                        row["TimeTaken"],
                        playedAt
                    );
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi load lịch sử: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnTabProgress_Click(object sender, EventArgs e)
        {
            _showingProgress = true;
            btnTabProgress.BackColor = Color.FromArgb(255, 140, 0);
            btnTabHistory.BackColor = Color.FromArgb(100, 65, 30);
            LoadProgress();
        }

        private void BtnTabHistory_Click(object sender, EventArgs e)
        {
            _showingProgress = false;
            btnTabHistory.BackColor = Color.FromArgb(255, 140, 0);
            btnTabProgress.BackColor = Color.FromArgb(100, 65, 30);
            LoadHistory();
        }

        private async void DeletePlayer(int playerID, string username)
        {
            var result = MessageBox.Show($"Xóa người chơi \"{username}\"?\nToàn bộ dữ liệu sẽ bị xóa!",
                "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (result != DialogResult.Yes) return;

            try
            {
                await Task.Run(() => _scoreBUS.DeleteScoreHistoryByPlayer(playerID));
                await Task.Run(() => _progressBUS.DeleteProgressByPlayer(playerID));
                await Task.Run(() => _playerBUS.DeletePlayer(playerID));

                if (_selectedPlayerID == playerID)
                {
                    _selectedPlayerID = -1;
                    _selectedUsername = "";
                    lblSelectedPlayer.Text = "Chọn người chơi để xem chi tiết";
                    dgvDetail.Rows.Clear();
                }

                await LoadPlayers();
                await LoadStats();
                MessageBox.Show("Xóa thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi xóa: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnResetPP_Click(object sender, EventArgs e)
        {
            if (_selectedPlayerID < 0) { MessageBox.Show("Chọn người chơi!"); return; }

            var result = MessageBox.Show($"Reset tiến độ của \"{_selectedUsername}\"?",
                "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (result != DialogResult.Yes) return;

            await Task.Run(() => _progressBUS.DeleteProgressByPlayer(_selectedPlayerID));
            LoadProgress();
            MessageBox.Show("Reset thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async void BtnResetSH_Click(object sender, EventArgs e)
        {
            if (_selectedPlayerID < 0) { MessageBox.Show("Chọn người chơi!"); return; }

            var result = MessageBox.Show($"Reset lịch sử của \"{_selectedUsername}\"?",
                "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (result != DialogResult.Yes) return;

            await Task.Run(() => _scoreBUS.DeleteScoreHistoryByPlayer(_selectedPlayerID));
            LoadHistory();
            MessageBox.Show("Reset thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async void BtnResetAll_Click(object sender, EventArgs e)
        {
            if (_selectedPlayerID < 0) { MessageBox.Show("Chọn người chơi!"); return; }

            var result = MessageBox.Show($"Reset TẤT CẢ dữ liệu của \"{_selectedUsername}\"?\nKhông thể hoàn tác!",
                "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (result != DialogResult.Yes) return;

            await Task.Run(() => _scoreBUS.DeleteScoreHistoryByPlayer(_selectedPlayerID));
            await Task.Run(() => _progressBUS.DeleteProgressByPlayer(_selectedPlayerID));

            // Reset thống kê người chơi về 0
            await Task.Run(() => _playerBUS.ResetPlayerStats(_selectedPlayerID));

            await LoadPlayers();
            await LoadStats();
            dgvDetail.Rows.Clear();
            MessageBox.Show("Reset hoàn tất!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnBack_Click(object sender, EventArgs e)
        {
            _topics.Show();
            this.Close();
        }
    }
}