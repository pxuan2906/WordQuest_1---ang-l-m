using System.Data;
using Microsoft.Data.SqlClient;
using WordQuest.DTO;

namespace WordQuest.DAL
{
    public class WordDAL
    {
        public DataTable GetAllWords()
        {
            const string sql = @"SELECT w.WordID, t.TopicName, w.EnglishWord, w.Phonetic,
                                        w.VietnameseMeaning, w.DifficultyLevel, w.EmojiIcon, w.ImagePath
                                 FROM Words w INNER JOIN Topics t ON w.TopicID = t.TopicID
                                 ORDER BY t.TopicName, w.EnglishWord";
            return DatabaseHelper.ExecuteQuery(sql);
        }

        public DataTable GetWordsByTopic(int topicID)
        {
            const string sql = @"SELECT WordID, EnglishWord, Phonetic, VietnameseMeaning,
                                        DifficultyLevel, EmojiIcon, ImagePath, ImageID
                                 FROM Words WHERE TopicID = @tid ORDER BY EnglishWord";
            return DatabaseHelper.ExecuteQuery(sql, new SqlParameter("@tid", topicID));
        }

        public DataTable GetWordsByTopicAndDifficulty(int topicID, int difficultyLevel, int count)
        {
            const string sql = @"SELECT TOP (@count) WordID, EnglishWord, VietnameseMeaning,
                                        Phonetic, EmojiIcon, ImagePath, ImageID, DifficultyLevel
                                 FROM Words WHERE TopicID = @topicID AND DifficultyLevel = @difficulty
                                 ORDER BY NEWID()";
            return DatabaseHelper.ExecuteQuery(sql,
                new SqlParameter("@count", count),
                new SqlParameter("@topicID", topicID),
                new SqlParameter("@difficulty", difficultyLevel));
        }

        public DataTable GetWordsByLevelID(int levelID)
        {
            const string sql = @"SELECT w.WordID, w.EnglishWord, w.VietnameseMeaning,
                                        w.Phonetic, w.EmojiIcon, w.ImagePath, w.ImageID, w.DifficultyLevel
                                 FROM LevelWords lw
                                 JOIN Words w ON lw.WordID = w.WordID
                                 WHERE lw.LevelID = @LevelID";
            return DatabaseHelper.ExecuteQuery(sql, new SqlParameter("@LevelID", levelID));
        }

        public DataTable SearchWords(string keyword, string difficulty, string imageFilter)
        {
            string sql = @"SELECT w.WordID, t.TopicName, w.EnglishWord, w.Phonetic,
                                  w.VietnameseMeaning, w.DifficultyLevel, w.EmojiIcon, w.ImagePath
                           FROM Words w INNER JOIN Topics t ON w.TopicID = t.TopicID WHERE 1=1";

            if (!string.IsNullOrEmpty(keyword))
                sql += " AND (w.EnglishWord LIKE @kw OR w.VietnameseMeaning LIKE @kw OR w.Phonetic LIKE @kw)";

            if (!string.IsNullOrEmpty(difficulty) && difficulty != "Tất cả")
                sql += " AND w.DifficultyLevel = @diff";

            if (imageFilter == "Có ảnh" || imageFilter == "CA3 nh")
                sql += " AND ( (w.ImagePath IS NOT NULL AND w.ImagePath != '') OR w.ImageID IS NOT NULL )";
            else if (imageFilter == "Chưa có ảnh" || imageFilter == "Cha cA3 nh")
                sql += " AND (w.ImagePath IS NULL OR w.ImagePath = '') AND w.ImageID IS NULL";

            sql += " ORDER BY t.TopicName, w.EnglishWord";

            var parameters = new List<SqlParameter>();
            if (!string.IsNullOrEmpty(keyword))
                parameters.Add(new SqlParameter("@kw", "%" + keyword + "%"));
            if (!string.IsNullOrEmpty(difficulty) && difficulty != "Tất cả")
                parameters.Add(new SqlParameter("@diff", difficulty));

            return DatabaseHelper.ExecuteQuery(sql, parameters.ToArray());
        }

        public WordDTO? GetWordByID(int wordID)
        {
            const string sql = @"SELECT w.WordID, w.TopicID, t.TopicName, w.EnglishWord, w.Phonetic,
                                         w.VietnameseMeaning, w.DifficultyLevel, w.EmojiIcon,
                                         w.ImagePath, w.ImageID
                                  FROM Words w INNER JOIN Topics t ON w.TopicID = t.TopicID
                                  WHERE w.WordID = @id";
            var dt = DatabaseHelper.ExecuteQuery(sql, new SqlParameter("@id", wordID));
            if (dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];
            return new WordDTO
            {
                WordID = Convert.ToInt32(row["WordID"]),
                TopicID = Convert.ToInt32(row["TopicID"]),
                TopicName = row["TopicName"].ToString() ?? "",
                EnglishWord = row["EnglishWord"].ToString() ?? "",
                Phonetic = row["Phonetic"].ToString() ?? "",
                VietnameseMeaning = row["VietnameseMeaning"].ToString() ?? "",
                DifficultyLevel = Convert.ToInt32(row["DifficultyLevel"]),
                EmojiIcon = row["EmojiIcon"].ToString() ?? "",
                ImagePath = row["ImagePath"].ToString() ?? "",
                ImageID = row["ImageID"] == DBNull.Value ? null : Convert.ToInt32(row["ImageID"])
            };
        }

        public int InsertWord(WordDTO word)
        {
            const string sql = @"INSERT INTO Words (TopicID, EnglishWord, Phonetic, VietnameseMeaning, DifficultyLevel, EmojiIcon, ImagePath, ImageID)
                                 VALUES (@topicID, @en, @phonetic, @vi, @diff, @emoji, @img, @imageID);
                                 SELECT SCOPE_IDENTITY();";
            return Convert.ToInt32(DatabaseHelper.ExecuteScalar(sql, new SqlParameter[]
                {
                new SqlParameter("@topicID", word.TopicID),
                new SqlParameter("@en", word.EnglishWord),
                new SqlParameter("@phonetic", word.Phonetic),
                new SqlParameter("@vi", word.VietnameseMeaning),
                new SqlParameter("@diff", word.DifficultyLevel),
                new SqlParameter("@emoji", word.EmojiIcon),
                new SqlParameter("@img", (object)word.ImagePath ?? DBNull.Value),
                new SqlParameter("@imageID", (object?)word.ImageID ?? DBNull.Value)}));
        }

        public bool UpdateWord(WordDTO word)
        {
            const string sql = @"UPDATE Words SET TopicID = @topicID, EnglishWord = @en, Phonetic = @phonetic,
                                 VietnameseMeaning = @vi, DifficultyLevel = @diff, EmojiIcon = @emoji,
                                 ImagePath = @img, ImageID = @imageID
                                 WHERE WordID = @id";
            return DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter[]
                {
                new SqlParameter("@id", word.WordID),
                new SqlParameter("@topicID", word.TopicID),
                new SqlParameter("@en", word.EnglishWord),
                new SqlParameter("@phonetic", word.Phonetic),
                new SqlParameter("@vi", word.VietnameseMeaning),
                new SqlParameter("@diff", word.DifficultyLevel),
                new SqlParameter("@emoji", word.EmojiIcon),
                new SqlParameter("@img", (object)word.ImagePath ?? DBNull.Value),
                new SqlParameter("@imageID", (object?)word.ImageID ?? DBNull.Value)}) > 0;
        }

        public bool DeleteWord(int wordID)
        {
            const string sql = "DELETE FROM Words WHERE WordID = @id";
            return DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter[] { new SqlParameter("@id", wordID) }) > 0;
        }

        public bool IsWordInUse(int wordID)
        {
            const string sql = "SELECT COUNT(1) FROM LevelWords WHERE WordID = @id";
            return Convert.ToInt32(DatabaseHelper.ExecuteScalar(sql, new SqlParameter[] { new SqlParameter("@id", wordID) })) > 0;
        }

        public bool IsDuplicateEnglishWord(int topicID, string englishWord, int excludeWordID = 0)
        {
            const string sql = "SELECT COUNT(1) FROM Words WHERE TopicID = @tid AND EnglishWord = @word AND WordID != @id";
            return Convert.ToInt32(DatabaseHelper.ExecuteScalar(sql, new SqlParameter[]
                {
                new SqlParameter("@tid", topicID),
                new SqlParameter("@word", englishWord),
                new SqlParameter("@id", excludeWordID)})) > 0;
        }
        public List<WordDTO> GetWords(WordFilterDTO filter)
        {
            string sql = @"SELECT TOP 1000 w.WordID, w.TopicID, t.TopicName,
                          w.EnglishWord, w.Phonetic, w.VietnameseMeaning,
                          w.DifficultyLevel, w.EmojiIcon, w.ImagePath, w.ImageID
                   FROM Words w
                   INNER JOIN Topics t ON w.TopicID = t.TopicID
                   WHERE 1=1";

            var parameters = new List<SqlParameter>();

            if (filter.TopicID != -1)
            {
                sql += " AND w.TopicID = @topicID";
                parameters.Add(new SqlParameter("@topicID", filter.TopicID));
            }

            if (filter.Difficulty != "Tất cả")
            {
                sql += " AND w.DifficultyLevel = @diff";
                parameters.Add(new SqlParameter("@diff", filter.Difficulty));
            }

            if (filter.ImageFilter == "Có ảnh" || filter.ImageFilter == "CA3 nh")
            {
                sql += " AND ( (w.ImagePath IS NOT NULL AND w.ImagePath != '') OR w.ImageID IS NOT NULL )";
            }
            else if (filter.ImageFilter == "Chưa có ảnh" || filter.ImageFilter == "Cha cA3 nh")
            {
                sql += " AND (w.ImagePath IS NULL OR w.ImagePath = '') AND w.ImageID IS NULL";
            }

            if (!string.IsNullOrEmpty(filter.Keyword))
            {
                sql += " AND (w.EnglishWord LIKE @kw OR w.VietnameseMeaning LIKE @kw OR w.Phonetic LIKE @kw)";
                parameters.Add(new SqlParameter("@kw", $"%{filter.Keyword}%"));
            }

            sql += " ORDER BY t.TopicName, w.EnglishWord";

            var dt = DatabaseHelper.ExecuteQuery(sql, parameters.ToArray());

            // map sang DTO
            var list = new List<WordDTO>();

            foreach (DataRow row in dt.Rows)
            {
                list.Add(new WordDTO
                {
                    WordID = Convert.ToInt32(row["WordID"]),
                    TopicID = Convert.ToInt32(row["TopicID"]),
                    TopicName = row["TopicName"].ToString() ?? "",
                    EnglishWord = row["EnglishWord"].ToString() ?? "",
                    Phonetic = row["Phonetic"].ToString() ?? "",
                    VietnameseMeaning = row["VietnameseMeaning"].ToString() ?? "",
                    DifficultyLevel = Convert.ToInt32(row["DifficultyLevel"]),
                    EmojiIcon = row["EmojiIcon"].ToString() ?? "",
                    ImagePath = row["ImagePath"].ToString() ?? "",
                    ImageID = row["ImageID"] == DBNull.Value ? null : Convert.ToInt32(row["ImageID"])
                });
            }

            return list;
        }
    }
}