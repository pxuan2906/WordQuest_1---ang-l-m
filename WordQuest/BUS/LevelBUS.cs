using System;
using System.Data;
using WordQuest.DAL;
using WordQuest.DTO;

namespace WordQuest.BUS
{
    public class LevelBUS
    {
        private readonly LevelDAL _levelDAL = new();

        public DataTable GetLevelsByTopic(int topicID) => _levelDAL.GetLevelsByTopic(topicID);

        public LevelDTO? GetLevelByID(int levelID) => _levelDAL.GetLevelByID(levelID);

        public int AddLevel(LevelDTO level)
        {
            if (level.TopicID <= 0)
                throw new Exception("ID chủ đề không hợp lệ!");
            if (string.IsNullOrWhiteSpace(level.LevelName))
                throw new Exception("Tên màn không được để trống!");
            if (string.IsNullOrWhiteSpace(level.DifficultyLevel))
                throw new Exception("Độ khó không được để trống!");
            if (level.QuestionCount < 1 || level.QuestionCount > 50)
                throw new Exception("Số câu hỏi phải từ 1 đến 50!");

            return _levelDAL.InsertLevel(level);
        }

        public bool UpdateLevel(LevelDTO level)
        {
            if (level.LevelID <= 0)
                throw new Exception("ID màn không hợp lệ!");
            if (string.IsNullOrWhiteSpace(level.LevelName))
                throw new Exception("Tên màn không được để trống!");

            return _levelDAL.UpdateLevel(level);
        }

        public bool DeleteLevel(int levelID)
        {
            if (levelID <= 0)
                throw new Exception("ID màn không hợp lệ!");

            // Xóa tất cả từ liên kết trước
            _levelDAL.ClearLevelWords(levelID);
            return _levelDAL.DeleteLevel(levelID);
        }

        public bool AddWordToLevel(int levelID, int wordID) => _levelDAL.AddWordToLevel(levelID, wordID);
        public bool RemoveWordFromLevel(int levelID, int wordID) => _levelDAL.RemoveWordFromLevel(levelID, wordID);
        public bool ClearLevelWords(int levelID) => _levelDAL.ClearLevelWords(levelID);
        public DataTable GetFixedWordsForLevel(int levelID) => _levelDAL.GetFixedWordsForLevel(levelID);
    }
}