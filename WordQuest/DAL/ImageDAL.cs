using System.Data;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace WordQuest.DAL
{
    public class ImageDAL
    {
        // ── Lấy danh sách ảnh (KHÔNG kèm binary để tránh tải nặng) ────────
        public DataTable GetAllImages(string keyword = "")
        {
            string sql = @"SELECT i.ImageID, i.ImageName,
                                  CASE WHEN EXISTS (SELECT 1 FROM Words w WHERE w.ImageID = i.ImageID) THEN 1 ELSE 0 END AS IsUsed
                           FROM Images i";
            if (!string.IsNullOrEmpty(keyword))
                sql += " WHERE i.ImageName LIKE @kw";
            sql += " ORDER BY i.ImageName";

            if (!string.IsNullOrEmpty(keyword))
                return DatabaseHelper.ExecuteQuery(sql, new SqlParameter[] { new SqlParameter("@kw", "%" + keyword + "%") });
            return DatabaseHelper.ExecuteQuery(sql);
        }

        // ── Lấy binary của một ảnh theo ImageID ───────────────────────────
        public byte[]? GetImageData(int imageID)
        {
            const string sql = "SELECT ImageData FROM Images WHERE ImageID = @id";
            var result = DatabaseHelper.ExecuteScalar(sql, new SqlParameter[] { new SqlParameter("@id", imageID) });
            if (result == null || result == DBNull.Value) return null;
            return (byte[])result;
        }

        // ── Lấy binary của một ảnh theo ImageID (Async) ──────────────────
        public async Task<byte[]?> GetImageDataAsync(int imageID)
        {
            const string sql = "SELECT ImageData FROM Images WHERE ImageID = @id";
            var result = await DatabaseHelper.ExecuteScalarAsync(sql, new SqlParameter[] { new SqlParameter("@id", imageID) });
            if (result == null || result == DBNull.Value) return null;
            return (byte[])result;
        }

        // ── Thêm ảnh mới (lưu binary trực tiếp) ──────────────────────────
        public int InsertImage(string imageName, byte[] imageData)
        {
            const string sql = @"INSERT INTO Images (ImageName, ImageData)
                                 VALUES (@name, @data);
                                 SELECT SCOPE_IDENTITY();";
            var result = DatabaseHelper.ExecuteScalar(sql, new SqlParameter[]
            {
                new SqlParameter("@name", imageName),
                new SqlParameter("@data", imageData)     // byte[] → VARBINARY(MAX)
            });
            return Convert.ToInt32(result);
        }

        // ── Cập nhật binary của ảnh đã có ────────────────────────────────
        public bool UpdateImageData(int imageID, byte[] imageData)
        {
            const string sql = "UPDATE Images SET ImageData = @data WHERE ImageID = @id";
            return DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter[]
            {
                new SqlParameter("@id",   imageID),
                new SqlParameter("@data", imageData)
            }) > 0;
        }

        // ── Xóa ảnh ──────────────────────────────────────────────────────
        public bool DeleteImage(int imageID)
        {
            const string sql = "DELETE FROM Images WHERE ImageID = @id";
            return DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter[] { new SqlParameter("@id", imageID) }) > 0;
        }

        // ── Kiểm tra ảnh có đang dùng không (theo ImageID trên Words) ────
        public bool IsImageInUse(int imageID)
        {
            const string sql = "SELECT COUNT(1) FROM Words WHERE ImageID = @id";
            var result = DatabaseHelper.ExecuteScalar(sql, new SqlParameter[] { new SqlParameter("@id", imageID) });
            return Convert.ToInt32(result ?? 0) > 0;
        }

        // ── Kiểm tra tên ảnh đã tồn tại chưa ────────────────────────────
        public bool IsImageNameExists(string imageName)
        {
            const string sql = "SELECT COUNT(1) FROM Images WHERE ImageName = @name";
            var result = DatabaseHelper.ExecuteScalar(sql, new SqlParameter[] { new SqlParameter("@name", imageName) });
            return Convert.ToInt32(result ?? 0) > 0;
        }
    }
}