using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using WordQuest.BUS;

namespace WordQuest.GUI
{
    public partial class frmImage : Form
    {
        // Trả về ImageID thay vì đường dẫn file
        public int SelectedImageID { get; private set; } = -1;

        private readonly ImageBUS _imageBUS = new();
        private static readonly HttpClient _httpClient = new();
        private static string PIXABAY_API_KEY => AppConfig.PixabayApiKey;

        public frmImage()
        {
            InitializeComponent();
        }

        private async void frmImage_Load(object sender, EventArgs e)
        {
            SetupControls();
            ShowTab(1);
            await LoadLibrary();
        }

        private void SetupControls()
        {
            cboFilterImage.Items.Clear();
            cboFilterImage.Items.AddRange(new[] { "Tất cả", "Đang dùng", "Chưa dùng" });
            cboFilterImage.SelectedIndex = 0;

            imgListLarge.ImageSize = new Size(80, 80);
            imgListPixabay.ImageSize = new Size(80, 80);

            lvImages.LargeImageList = imgListLarge;
            lvPixResult.LargeImageList = imgListPixabay;

            // Enable double buffering
            try
            {
                var prop = typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                prop?.SetValue(lvImages, true, null);
                prop?.SetValue(lvPixResult, true, null);
            }
            catch { }

            picPreview.Image = null;
        }

        private void ShowTab(int tab)
        {
            pnlLibrary.Visible = (tab == 1);
            pnlPixabay.Visible = (tab == 2);
            pnlPixabay.Location = pnlLibrary.Location;
            pnlPixabay.Size = pnlLibrary.Size;

            btnTab1.BackColor = tab == 1 ? Color.FromArgb(37, 99, 176) : Color.FromArgb(220, 220, 230);
            btnTab2.BackColor = tab == 2 ? Color.FromArgb(37, 99, 176) : Color.FromArgb(220, 220, 230);
            btnTab1.ForeColor = tab == 1 ? Color.White : Color.FromArgb(80, 80, 80);
            btnTab2.ForeColor = tab == 2 ? Color.White : Color.FromArgb(80, 80, 80);
        }

        // ── Nạp danh sách ảnh từ DB (không kèm binary để tránh chậm) ─────
        private async Task LoadLibrary(string keyword = "", string filter = "Tất cả")
        {
            lvImages.BeginUpdate();
            lvImages.Items.Clear();
            imgListLarge.Images.Clear();

            var dt = await Task.Run(() => _imageBUS.GetAllImages(keyword));

            int index = 0;
            foreach (DataRow row in dt.Rows)
            {
                bool isUsed = Convert.ToInt32(row["IsUsed"]) == 1;
                int imageID = Convert.ToInt32(row["ImageID"]);
                string imageName = row["ImageName"].ToString() ?? "";

                if (filter == "Đang dùng" && !isUsed) continue;
                if (filter == "Chưa dùng" && isUsed) continue;

                // Tải thumbnail binary từ DB (lazy load mỗi ảnh)
                Image img = await Task.Run(() =>
                {
                    var data = _imageBUS.GetImageData(imageID);
                    return LoadThumbnailFromBytes(data, 80, 80);
                });

                string key = imageID.ToString();
                imgListLarge.Images.Add(key, img);

                var item = new ListViewItem(imageName) { ImageKey = key, Tag = row };
                item.ForeColor = isUsed ? Color.FromArgb(29, 78, 216) : Color.FromArgb(120, 120, 120);
                lvImages.Items.Add(item);

                index++;
                if (index % 20 == 0)
                    await Task.Delay(1); // giữ UI responsive
            }

            lvImages.EndUpdate();
            lblStatusBar.Text = $"Tổng: {lvImages.Items.Count} ảnh";
        }

        /// <summary>
        /// Chuyển byte[] → Bitmap thu nhỏ (thumbnail) để hiển thị trong ListView.
        /// </summary>
        private Image LoadThumbnailFromBytes(byte[]? data, int width, int height)
        {
            if (data == null || data.Length == 0)
                return SystemIcons.Question.ToBitmap();
            try
            {
                using var ms = new MemoryStream(data);
                using var tmp = Image.FromStream(ms);
                var bmp = new Bitmap(width, height);
                using var g = Graphics.FromImage(bmp);
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.Clear(Color.Transparent);
                g.DrawImage(tmp, 0, 0, width, height);
                return bmp;
            }
            catch { return SystemIcons.Question.ToBitmap(); }
        }

        // ── Thêm ảnh từ file ─────────────────────────────────────────────
        private async void btnAddImage_Click(object sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog();
            dlg.Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp";
            if (dlg.ShowDialog() != DialogResult.OK) return;

            int newImageID = await Task.Run(() => _imageBUS.AddImageFromFile(dlg.FileName));
            SelectedImageID = newImageID;
            await LoadLibrary();
            MessageBox.Show("Thêm ảnh thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

            // Highlight ảnh vừa thêm
            SelectListViewItemByID(newImageID);
        }

        // ── Xóa ảnh ─────────────────────────────────────────────────────
        private async void btnDeleteImage_Click(object sender, EventArgs e)
        {
            if (lvImages.SelectedItems.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn ảnh cần xóa!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var row = (DataRow)lvImages.SelectedItems[0].Tag;
            bool isUsed = Convert.ToInt32(row["IsUsed"]) == 1;
            int imageID = Convert.ToInt32(row["ImageID"]);

            if (isUsed)
            {
                MessageBox.Show("Ảnh này đang được dùng! Không thể xóa.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var confirm = MessageBox.Show("Xóa ảnh này?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            await Task.Run(() => _imageBUS.DeleteImage(imageID));
            SetPreviewImage(null);
            await LoadLibrary();
        }

        // ── Tìm kiếm / Lọc ───────────────────────────────────────────────
        private async void btnSearchImage_Click(object sender, EventArgs e)
        {
            await LoadLibrary(txtSearchImage.Text.Trim(), cboFilterImage.SelectedItem?.ToString() ?? "Tất cả");
        }

        private async void cboFilterImage_SelectedIndexChanged(object sender, EventArgs e)
        {
            await LoadLibrary(txtSearchImage.Text.Trim(), cboFilterImage.SelectedItem?.ToString() ?? "Tất cả");
        }

        // ── Preview khi chọn ảnh trong ListView ──────────────────────────
        private async void lvImages_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lvImages.SelectedItems.Count == 0) return;
            var row = (DataRow)lvImages.SelectedItems[0].Tag;
            int imageID = Convert.ToInt32(row["ImageID"]);
            bool isUsed = Convert.ToInt32(row["IsUsed"]) == 1;
            string imageName = row["ImageName"].ToString() ?? "";

            // Load full-size binary từ DB để preview
            var data = await Task.Run(() => _imageBUS.GetImageData(imageID));
            Image? previewImg = ImageBUS.BytesToImage(data);
            SetPreviewImage(previewImg);

            lblFileName.Text = $"Tên: {imageName}";
            lblFilePath.Text = $"ImageID: {imageID}";
            lblFileStatus.Text = isUsed ? "Trạng thái: Đang dùng" : "Trạng thái: Chưa dùng";
        }

        // ── Pixabay search ───────────────────────────────────────────────
        private async void btnPixSearch_Click(object sender, EventArgs e)
        {
            string keyword = txtPixSearch.Text.Trim();
            if (string.IsNullOrEmpty(keyword))
            {
                MessageBox.Show("Vui lòng nhập từ tiếng Anh!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            btnPixSearch.Enabled = false;
            btnPixSearch.Text = "Đang tìm...";
            lvPixResult.Items.Clear();
            imgListPixabay.Images.Clear();

            try
            {
                string url = $"https://pixabay.com/api/?key={PIXABAY_API_KEY}&q={Uri.EscapeDataString(keyword)}&image_type=illustration&per_page=15&safesearch=true";
                string json = await _httpClient.GetStringAsync(url);
                using var doc = JsonDocument.Parse(json);
                var hits = doc.RootElement.GetProperty("hits");

                int index = 0;
                foreach (var hit in hits.EnumerateArray())
                {
                    string previewUrl = hit.GetProperty("previewURL").GetString() ?? "";
                    string tags = hit.GetProperty("tags").GetString() ?? "";
                    int pixID = hit.GetProperty("id").GetInt32();

                    byte[] imgBytes = await _httpClient.GetByteArrayAsync(previewUrl);
                    using var ms = new MemoryStream(imgBytes);
                    using var tmp = Image.FromStream(ms);
                    var img = new Bitmap(tmp);

                    string key = $"pix_{index}";
                    imgListPixabay.Images.Add(key, img);

                    var item = new ListViewItem(tags.Length > 15 ? tags[..15] + "..." : tags)
                    {
                        ImageKey = key,
                        Tag = new PixabayResult { PixID = pixID, Tags = tags, PreviewURL = previewUrl, FullURL = hit.GetProperty("largeImageURL").GetString() ?? previewUrl }
                    };
                    lvPixResult.Items.Add(item);
                    index++;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tìm ảnh: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnPixSearch.Enabled = true;
                btnPixSearch.Text = "🔍 Tìm ảnh trên Pixabay";
            }
        }

        private void lvPixResult_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lvPixResult.SelectedItems.Count == 0) return;
            var result = (PixabayResult)lvPixResult.SelectedItems[0].Tag;
            string key = lvPixResult.SelectedItems[0].ImageKey;
            if (imgListPixabay.Images.ContainsKey(key))
                SetPreviewImage(new Bitmap(imgListPixabay.Images[key]));

            lblFileName.Text = $"Tags: {result.Tags}";
            lblFilePath.Text = $"Nguồn: Pixabay #{result.PixID}";
            lblFileStatus.Text = "Trạng thái: Chưa tải về";
        }

        // ── Tải ảnh Pixabay → lưu binary vào DB ─────────────────────────
        private async void btnDownload_Click(object sender, EventArgs e)
        {
            if (lvPixResult.SelectedItems.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn ảnh cần tải!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var result = (PixabayResult)lvPixResult.SelectedItems[0].Tag;
            string fileName = $"pixabay_{result.PixID}";

            btnDownload.Enabled = false;
            btnDownload.Text = "Đang tải...";

            try
            {
                // Tải byte[] từ Pixabay
                byte[] imgBytes = await _httpClient.GetByteArrayAsync(result.FullURL);

                // Lưu trực tiếp vào DB (không cần file vật lý)
                int newImageID = await Task.Run(() => _imageBUS.AddImageFromBytes(imgBytes, fileName));
                SelectedImageID = newImageID;

                string imageName = result.Tags.Split(',')[0].Trim();
                MessageBox.Show($"Đã lưu ảnh '{imageName}' vào database!", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);

                ShowTab(1);
                await LoadLibrary();
                SelectListViewItemByID(newImageID);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải ảnh: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnDownload.Enabled = true;
                btnDownload.Text = "⬇ Tải về & lưu vào database";
            }
        }

        // ── Chọn ảnh và đóng form ─────────────────────────────────────────
        private void btnSelectImage_Click(object sender, EventArgs e)
        {
            if (pnlLibrary.Visible)
            {
                if (lvImages.SelectedItems.Count == 0)
                {
                    MessageBox.Show("Vui lòng chọn ảnh trong thư viện!", "Thông báo",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                var row = (DataRow)lvImages.SelectedItems[0].Tag;
                SelectedImageID = Convert.ToInt32(row["ImageID"]);
            }
            else // Tab Pixabay
            {
                if (SelectedImageID <= 0)
                {
                    MessageBox.Show("Vui lòng tải ảnh Pixabay về database trước!", "Thông báo",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        // ── Helper: Highlight item theo ImageID ──────────────────────────
        private void SelectListViewItemByID(int imageID)
        {
            foreach (ListViewItem it in lvImages.Items)
            {
                if (it.Tag is DataRow r && Convert.ToInt32(r["ImageID"]) == imageID)
                {
                    it.Selected = true;
                    lvImages.EnsureVisible(it.Index);
                    break;
                }
            }
        }

        private void SetPreviewImage(Image? newImage)
        {
            var old = picPreview.Image;
            picPreview.Image = newImage;
            old?.Dispose();
        }

        private void btnTab1_Click(object sender, EventArgs e) => ShowTab(1);
        private void btnTab2_Click(object sender, EventArgs e) => ShowTab(2);

        private class PixabayResult
        {
            public int PixID { get; set; }
            public string Tags { get; set; } = "";
            public string PreviewURL { get; set; } = "";
            public string FullURL { get; set; } = "";
        }
    }
}