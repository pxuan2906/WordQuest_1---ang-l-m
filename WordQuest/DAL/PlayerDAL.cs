using System;
using System.Data;
using Microsoft.Data.SqlClient;
using WordQuest.DTO;

namespace WordQuest.DAL
{
    public class PlayerDAL
    {
        public DataTable GetAllPlayers()
        {
            const string sql = "SELECT PlayerID, Username, TotalScore, TotalStars, DayStreak, LastPlayed, CreatedAt FROM Players ORDER BY TotalScore DESC";
            return DatabaseHelper.ExecuteQuery(sql);
        }

        public PlayerDTO? GetPlayerByID(int playerID)
        {
            const string sql = "SELECT PlayerID, Username, TotalScore, TotalStars, DayStreak, LastPlayed, CreatedAt FROM Players WHERE PlayerID = @id";
            var dt = DatabaseHelper.ExecuteQuery(sql, new SqlParameter("@id", playerID));
            if (dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];
            return new PlayerDTO
            {
                PlayerID = Convert.ToInt32(row["PlayerID"]),
                Username = row["Username"].ToString() ?? "",
                TotalScore = Convert.ToInt32(row["TotalScore"]),
                TotalStars = Convert.ToInt32(row["TotalStars"]),
                DayStreak = Convert.ToInt32(row["DayStreak"]),
                CreatedAt = Convert.ToDateTime(row["CreatedAt"]),
                LastPlayed = row["LastPlayed"] == DBNull.Value ? null : Convert.ToDateTime(row["LastPlayed"])
            };
        }

        public PlayerDTO? GetPlayerByUsername(string username)
        {
            const string sql = "SELECT PlayerID, Username, TotalScore, TotalStars, DayStreak, LastPlayed, CreatedAt FROM Players WHERE Username = @name";
            var dt = DatabaseHelper.ExecuteQuery(sql, new SqlParameter("@name", username));
            if (dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];
            return new PlayerDTO
            {
                PlayerID = Convert.ToInt32(row["PlayerID"]),
                Username = row["Username"].ToString() ?? "",
                TotalScore = Convert.ToInt32(row["TotalScore"]),
                TotalStars = Convert.ToInt32(row["TotalStars"]),
                DayStreak = Convert.ToInt32(row["DayStreak"]),
                CreatedAt = Convert.ToDateTime(row["CreatedAt"]),
                LastPlayed = row["LastPlayed"] == DBNull.Value ? null : Convert.ToDateTime(row["LastPlayed"])
            };
        }

        public int InsertPlayer(string username)
        {
            const string sql = @"INSERT INTO Players (Username) OUTPUT INSERTED.PlayerID VALUES (@name)";
            return Convert.ToInt32(DatabaseHelper.ExecuteScalar(sql, new SqlParameter[] { new SqlParameter("@name", username) }));
        }

        public bool UpdatePlayerStats(int playerID, int scoreEarned, int starsEarned)
        {
            const string sql = @"UPDATE Players 
                                 SET TotalScore = TotalScore + @score,
                                     TotalStars = TotalStars + @stars,
                                     LastPlayed = GETDATE()
                                 WHERE PlayerID = @id";
            return DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter[]
            {
                new SqlParameter("@id", playerID),
                new SqlParameter("@score", scoreEarned),
                new SqlParameter("@stars", starsEarned)
            }) > 0;
        }

        public bool UpdatePlayerStreak(int playerID, int newStreak)
        {
            const string sql = "UPDATE Players SET DayStreak = @streak WHERE PlayerID = @id";
            return DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter[]
            {
                new SqlParameter("@id", playerID),
                new SqlParameter("@streak", newStreak)
            }) > 0;
        }

        /// <summary>
        /// Tính và cập nhật DayStreak theo ngày thực sự:
        /// - Cùng ngày hôm nay   → giữ nguyên streak (không cộng 2 lần)
        /// - Ngày hôm qua        → tăng streak + 1
        /// - Bỏ 2+ ngày          → reset về 1 (bắt đầu lại)
        /// - Chưa bao giờ chơi  → khởi tạo streak = 1
        /// Trả về (newStreak, isNewDay): newStreak = giá trị sau cập nhật,
        /// isNewDay = true nếu thực sự chuyển ngày (dùng để thông báo UI).
        /// </summary>
        public (int newStreak, bool isNewDay) UpdateDayStreak(int playerID)
        {
            // Lấy LastPlayed và DayStreak hiện tại
            const string selectSql = "SELECT DayStreak, LastPlayed FROM Players WHERE PlayerID = @id";
            var dt = DatabaseHelper.ExecuteQuery(selectSql, new SqlParameter("@id", playerID));
            if (dt.Rows.Count == 0) return (0, false);

            var row = dt.Rows[0];
            int currentStreak = Convert.ToInt32(row["DayStreak"]);
            DateTime today = DateTime.Today;

            DateTime? lastPlayed = row["LastPlayed"] == DBNull.Value ? null : Convert.ToDateTime(row["LastPlayed"]);
            var (newStreak, isNewDay) = CalculateNewStreak(lastPlayed, currentStreak, DateTime.Today);

            UpdateStreakInDB(playerID, newStreak);
            return (newStreak, isNewDay);
        }

        /// <summary>
        /// Hàm logic thuần (Pure logic) để tính toán streak.
        /// Đưa ra public static để dễ dàng Unit Test mà không cần DB.
        /// </summary>
        public static (int newStreak, bool isNewDay) CalculateNewStreak(DateTime? lastPlayed, int currentStreak, DateTime today)
        {
            if (lastPlayed == null)
                return (1, true);

            int daysDiff = (today.Date - lastPlayed.Value.Date).Days;

            if (daysDiff == 0) return (currentStreak, false); // Cùng ngày
            if (daysDiff == 1) return (currentStreak + 1, true); // Chơi liên tiếp
            
            return (1, true); // Bỏ 2+ ngày, reset

        }

        private void UpdateStreakInDB(int playerID, int newStreak)
        {
            const string sql = @"UPDATE Players 
                                 SET DayStreak = @streak,
                                     LastPlayed = GETDATE()
                                 WHERE PlayerID = @id";
            DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter[]
            {
                new SqlParameter("@id", playerID),
                new SqlParameter("@streak", newStreak)
            });
        }

        public bool DeletePlayer(int playerID)
        {
            const string sql = "DELETE FROM Players WHERE PlayerID = @id";
            return DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter[] { new SqlParameter("@id", playerID) }) > 0;
        }

        public bool ResetPlayerStats(int playerID)
        {
            const string sql = "UPDATE Players SET TotalScore = 0, TotalStars = 0, DayStreak = 0 WHERE PlayerID = @id";
            return DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter[] { new SqlParameter("@id", playerID) }) > 0;
        }

        public int GetTotalPlayers()
        {
            const string sql = "SELECT COUNT(*) FROM Players";
            return Convert.ToInt32(DatabaseHelper.ExecuteScalar(sql));
        }

        public int GetTopScore()
        {
            const string sql = "SELECT ISNULL(MAX(TotalScore), 0) FROM Players";
            return Convert.ToInt32(DatabaseHelper.ExecuteScalar(sql));
        }

        public int GetTopStreak()
        {
            const string sql = "SELECT ISNULL(MAX(DayStreak), 0) FROM Players";
            return Convert.ToInt32(DatabaseHelper.ExecuteScalar(sql));
        }
    }
}