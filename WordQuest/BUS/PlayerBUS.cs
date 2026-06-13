// BUS/PlayerBUS.cs — Gộp PlayerBUS + PlayerProgressBUS + ScoreHistoryBUS
using System;
using System.Data;
using WordQuest.DAL;
using WordQuest.DTO;

namespace WordQuest.BUS
{
    // ═════════════════════════════════════════════════════════════════════════
    // Quản lý tài khoản người chơi (đăng nhập, thống kê, streak)
    // ═════════════════════════════════════════════════════════════════════════
    public class PlayerBUS
    {
        private readonly PlayerDAL _playerDAL = new();

        public DataTable GetAllPlayers() => _playerDAL.GetAllPlayers();

        public PlayerDTO? GetPlayerByID(int playerID) => _playerDAL.GetPlayerByID(playerID);

        public PlayerDTO? GetPlayerByUsername(string username) => _playerDAL.GetPlayerByUsername(username);

        public int GetOrCreatePlayer(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new Exception("Tên người chơi không được để trống!");
            if (username.Length < 2)
                throw new Exception("Tên phải có ít nhất 2 ký tự!");

            var existing = _playerDAL.GetPlayerByUsername(username);
            if (existing != null)
                return existing.PlayerID;

            return _playerDAL.InsertPlayer(username);
        }

        public bool UpdatePlayerStats(int playerID, int scoreEarned, int starsEarned)
        {
            if (playerID <= 0)
                throw new Exception("ID người chơi không hợp lệ!");

            return _playerDAL.UpdatePlayerStats(playerID, scoreEarned, starsEarned);
        }

        public bool UpdatePlayerStreak(int playerID, int newStreak) => _playerDAL.UpdatePlayerStreak(playerID, newStreak);

        /// <summary>
        /// Gọi ngay khi người chơi đăng nhập thành công.
        /// Tự động tính streak dựa vào ngày thực tế:
        ///   - Cùng ngày   → không đổi
        ///   - Hôm qua     → streak++
        ///   - Bỏ 2+ ngày → reset = 1
        /// Trả về (newStreak, isNewDay) để GUI hiển thị thông báo phù hợp.
        /// </summary>
        public (int newStreak, bool isNewDay) UpdateDayStreak(int playerID)
        {
            if (playerID <= 0) return (0, false);
            return _playerDAL.UpdateDayStreak(playerID);
        }

        public bool DeletePlayer(int playerID)
        {
            if (playerID <= 0)
                throw new Exception("ID người chơi không hợp lệ!");

            return _playerDAL.DeletePlayer(playerID);
        }

        public bool ResetPlayerStats(int playerID)
        {
            if (playerID <= 0)
                throw new Exception("ID người chơi không hợp lệ!");

            return _playerDAL.ResetPlayerStats(playerID);
        }

        public int GetTotalPlayers() => _playerDAL.GetTotalPlayers();
        public int GetTopScore() => _playerDAL.GetTopScore();
        public int GetTopStreak() => _playerDAL.GetTopStreak();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Quản lý tiến độ người chơi trong từng màn (lưu/đọc stars, best score)
    // ═════════════════════════════════════════════════════════════════════════
    public class PlayerProgressBUS
    {
        private readonly PlayerProgressDAL _playerProgressDAL = new();

        public DataTable GetPlayerProgress(int playerID, int topicID)
            => _playerProgressDAL.GetPlayerProgress(playerID, topicID);

        public DataTable GetAllPlayerProgress(int playerID)
            => _playerProgressDAL.GetAllPlayerProgress(playerID);

        public bool SaveProgress(int playerID, int topicID, int levelNum, int score, int stars)
        {
            if (playerID <= 0) throw new Exception("ID người chơi không hợp lệ!");
            if (topicID <= 0) throw new Exception("ID chủ đề không hợp lệ!");
            if (levelNum <= 0) throw new Exception("Số màn không hợp lệ!");

            return _playerProgressDAL.SaveOrUpdateProgress(playerID, topicID, levelNum, stars, score);
        }

        public bool DeleteProgressByPlayer(int playerID) => _playerProgressDAL.DeleteProgressByPlayer(playerID);
        public bool DeleteProgressByTopic(int topicID) => _playerProgressDAL.DeleteProgressByTopic(topicID);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Quản lý lịch sử điểm số và bảng xếp hạng
    // ═════════════════════════════════════════════════════════════════════════
    public class ScoreHistoryBUS
    {
        private readonly ScoreHistoryDAL _scoreHistoryDAL = new();

        public bool SaveScoreHistory(int playerID, int topicID, int levelNum, int score, int stars, int timeTaken)
        {
            if (playerID <= 0) throw new Exception("ID người chơi không hợp lệ!");
            if (topicID <= 0) throw new Exception("ID chủ đề không hợp lệ!");

            var history = new ScoreHistoryDTO
            {
                PlayerID = playerID,
                TopicID = topicID,
                LevelNum = levelNum,
                Score = score,
                Stars = stars,
                TimeTaken = timeTaken
            };
            return _scoreHistoryDAL.InsertScoreHistory(history);
        }

        public DataTable GetScoreHistoryByPlayer(int playerID) => _scoreHistoryDAL.GetScoreHistoryByPlayer(playerID);

        public DataTable GetLeaderboard() => _scoreHistoryDAL.GetLeaderboard();

        public bool DeleteScoreHistoryByPlayer(int playerID) => _scoreHistoryDAL.DeleteScoreHistoryByPlayer(playerID);

        public int GetTotalGames() => _scoreHistoryDAL.GetTotalGames();
    }
}