using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using WordQuest.DAL;

namespace WordQuest.BUS
{
    public class ImageBUS
    {
        private readonly ImageDAL _imageDAL = new();

        // ── Lấy danh sách ảnh (không kèm binary) ─────────────────────────
        public DataTable GetAllImages(string keyword = "") => _imageDAL.GetAllImages(keyword);

        // ── Chuyển đổi: Image ↔ byte[] ───────────────────────────────────

        /// <summary>
        /// Đọc file ảnh từ đĩa → trả về byte[] để lưu vào DB.
        /// </summary>
        public static byte[] ImageFileToBytes(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"File ảnh không tồn tại: {filePath}");
            return File.ReadAllBytes(filePath);
        }

        /// <summary>
        /// Chuyển byte[] từ DB → đối tượng Image để hiển thị PictureBox.
        /// Trả về null nếu dữ liệu rỗng hoặc lỗi.
        /// </summary>
        public static Image? BytesToImage(byte[]? data)
        {
            if (data == null || data.Length == 0) return null;
            try
            {
                using var ms = new MemoryStream(data);
                using var tmp = Image.FromStream(ms);
                return new Bitmap(tmp);   // Clone ra Bitmap để ms có thể đóng
            }
            catch { return null; }
        }

        /// <summary>
        /// Chuyển đối tượng Image → byte[] (PNG) để lưu DB.
        /// </summary>
        public static byte[] ImageToBytes(Image img)
        {
            using var ms = new MemoryStream();
            img.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            return ms.ToArray();
        }

        // ── Thêm ảnh từ file (đọc file → byte[] → lưu DB) ────────────────
        /// <summary>
        /// Đọc file ảnh từ đường dẫn, lưu binary vào DB.
        /// Trả về ImageID của bản ghi vừa tạo.
        /// </summary>
        public int AddImageFromFile(string sourceFilePath)
        {
            if (!File.Exists(sourceFilePath))
                throw new Exception("File ảnh không tồn tại!");

            string imageName = Path.GetFileNameWithoutExtension(sourceFilePath);

            // Tránh trùng tên: thêm số thứ tự nếu trùng
            string uniqueName = imageName;
            int suffix = 1;
            while (_imageDAL.IsImageNameExists(uniqueName))
                uniqueName = $"{imageName}_{suffix++}";

            byte[] imageData = ImageFileToBytes(sourceFilePath);
            return _imageDAL.InsertImage(uniqueName, imageData);
        }

        // ── Thêm ảnh từ byte[] (tải từ Pixabay, v.v.) ────────────────────
        /// <summary>
        /// Lưu byte[] ảnh vào DB với tên đề xuất.
        /// Trả về ImageID của bản ghi vừa tạo.
        /// </summary>
        public int AddImageFromBytes(byte[] imageData, string suggestedName)
        {
            string imageName = Path.GetFileNameWithoutExtension(suggestedName);

            string uniqueName = imageName;
            int suffix = 1;
            while (_imageDAL.IsImageNameExists(uniqueName))
                uniqueName = $"{imageName}_{suffix++}";

            return _imageDAL.InsertImage(uniqueName, imageData);
        }

        // ── Lấy binary của ảnh từ DB ──────────────────────────────────────
        public byte[]? GetImageData(int imageID) => _imageDAL.GetImageData(imageID);

        // ── Lấy Image để hiển thị trực tiếp ──────────────────────────────
        public Image? GetImage(int imageID)
        {
            var data = _imageDAL.GetImageData(imageID);
            return BytesToImage(data);
        }

        // ── Lấy Image để hiển thị trực tiếp (Async) ──────────────────────
        public async Task<Image?> GetImageAsync(int imageID)
        {
            var data = await _imageDAL.GetImageDataAsync(imageID);
            return BytesToImage(data);
        }

        // ── Xóa ảnh ──────────────────────────────────────────────────────
        public bool DeleteImage(int imageID)
        {
            if (_imageDAL.IsImageInUse(imageID))
                throw new Exception("Ảnh đang được dùng bởi một từ vựng! Không thể xóa.");

            return _imageDAL.DeleteImage(imageID);
        }
    }
}