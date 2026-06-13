using System;
using System.Data;
using Microsoft.Data.SqlClient;
using WordQuest.DTO;

namespace WordQuest.DAL
{
    public class ScoreHistoryDAL
    {
        public bool InsertScoreHistory(ScoreHistoryDTO history)
        {
            const string sql = @"INSERT INTO ScoreHistory (PlayerID, TopicID, LevelNum, Score, Stars, TimeTaken, PlayedAt)
                                 VALUES (@pid, @tid, @lvl, @score, @stars, @time, GETDATE())";
            return DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter[]
                {
                new SqlParameter("@pid", history.PlayerID),
                new SqlParameter("@tid", history.TopicID),
                new SqlParameter("@lvl", history.LevelNum),
                new SqlParameter("@score", history.Score),
                new SqlParameter("@stars", history.Stars),
                new SqlParameter("@time", history.TimeTaken)
                }) > 0;
        }

        public DataTable GetScoreHistoryByPlayer(int playerID)
        {
            const string sql = @"SELECT t.TopicName, sh.LevelNum, sh.Score, sh.Stars, sh.TimeTaken, sh.PlayedAt
                                 FROM ScoreHistory sh
                                 INNER JOIN Topics t ON sh.TopicID = t.TopicID
                                 WHERE sh.PlayerID = @pid
                                 ORDER BY sh.PlayedAt DESC";
            return DatabaseHelper.ExecuteQuery(sql, new SqlParameter("@pid", playerID));
        }

        public DataTable GetLeaderboard()
        {
            const string sql = @"SELECT ROW_NUMBER() OVER (ORDER BY TotalScore DESC) AS Hang,
                                        Username, TotalScore, TotalStars
                                 FROM Players ORDER BY TotalScore DESC";
            return DatabaseHelper.ExecuteQuery(sql);
        }

        public bool DeleteScoreHistoryByPlayer(int playerID)
        {
            const string sql = "DELETE FROM ScoreHistory WHERE PlayerID = @pid";
            return DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter[] { new SqlParameter("@pid", playerID) }) > 0;
        }

        public int GetTotalGames()
        {
            const string sql = "SELECT COUNT(*) FROM ScoreHistory";
            return Convert.ToInt32(DatabaseHelper.ExecuteScalar(sql));
        }
    }
}