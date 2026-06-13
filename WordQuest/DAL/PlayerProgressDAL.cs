using System;
using System.Data;
using Microsoft.Data.SqlClient;
using WordQuest.DTO;

namespace WordQuest.DAL
{
    public class PlayerProgressDAL
    {
        public DataTable GetPlayerProgress(int playerID, int topicID)
        {
            const string sql = "SELECT LevelNum, Stars, BestScore, IsCompleted, CompletedAt FROM PlayerProgress WHERE PlayerID = @pid AND TopicID = @tid";
            return DatabaseHelper.ExecuteQuery(sql,
                new SqlParameter("@pid", playerID),
                new SqlParameter("@tid", topicID));
        }

        public DataTable GetAllPlayerProgress(int playerID)
        {
            const string sql = @"SELECT t.TopicName, pp.LevelNum, pp.Stars, pp.BestScore, pp.IsCompleted, pp.CompletedAt
                                 FROM PlayerProgress pp
                                 INNER JOIN Topics t ON pp.TopicID = t.TopicID
                                 WHERE pp.PlayerID = @pid
                                 ORDER BY t.TopicName, pp.LevelNum";
            return DatabaseHelper.ExecuteQuery(sql, new SqlParameter("@pid", playerID));
        }

        public bool SaveOrUpdateProgress(int playerID, int topicID, int levelNum, int stars, int bestScore)
        {
            const string sql = @"IF EXISTS (SELECT 1 FROM PlayerProgress WHERE PlayerID = @pid AND TopicID = @tid AND LevelNum = @lvl)
                                 BEGIN
                                     UPDATE PlayerProgress
                                     SET Stars = CASE WHEN @stars > Stars THEN @stars ELSE Stars END,
                                         BestScore = CASE WHEN @score > BestScore THEN @score ELSE BestScore END,
                                         IsCompleted = 1,
                                         CompletedAt = GETDATE()
                                     WHERE PlayerID = @pid AND TopicID = @tid AND LevelNum = @lvl
                                 END
                                 ELSE
                                 BEGIN
                                     INSERT INTO PlayerProgress (PlayerID, TopicID, LevelNum, Stars, BestScore, IsCompleted, CompletedAt)
                                     VALUES (@pid, @tid, @lvl, @stars, @score, 1, GETDATE())
                                 END";
            return DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter[]
            {
                new SqlParameter("@pid", playerID),
                new SqlParameter("@tid", topicID),
                new SqlParameter("@lvl", levelNum),
                new SqlParameter("@stars", stars),
                new SqlParameter("@score", bestScore)
            }) > 0;
        }

        public bool DeleteProgressByPlayer(int playerID)
        {
            const string sql = "DELETE FROM PlayerProgress WHERE PlayerID = @pid";
            return DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter[] { new SqlParameter("@pid", playerID) }) > 0;
        }

        public bool DeleteProgressByTopic(int topicID)
        {
            const string sql = "DELETE FROM PlayerProgress WHERE TopicID = @tid";
            return DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter[] { new SqlParameter("@tid", topicID) }) > 0;
        }
    }
}