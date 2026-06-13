using System.Data;
using Microsoft.Data.SqlClient;
using WordQuest.DTO;

namespace WordQuest.DAL
{
    public class TopicDAL
    {
        public DataTable GetAllTopics()
        {
            const string sql = "SELECT TopicID, TopicName, TopicIcon, StarsToUnlock, ParentID, SortOrder FROM Topics ORDER BY SortOrder, TopicName";
            return DatabaseHelper.ExecuteQuery(sql);
        }

        public DataTable GetParentTopics()
        {
            const string sql = "SELECT TopicID, TopicName, TopicIcon, StarsToUnlock FROM Topics WHERE ParentID IS NULL ORDER BY SortOrder";
            return DatabaseHelper.ExecuteQuery(sql);
        }

        public DataTable GetChildTopics(int parentID)
        {
            const string sql = "SELECT TopicID, TopicName, TopicIcon, StarsToUnlock FROM Topics WHERE ParentID = @pid ORDER BY SortOrder";
            return DatabaseHelper.ExecuteQuery(sql, new SqlParameter("@pid", parentID));
        }

        public TopicDTO? GetTopicByID(int topicID)
        {
            const string sql = "SELECT TopicID, TopicName, TopicIcon, StarsToUnlock, ParentID, SortOrder FROM Topics WHERE TopicID = @id";
            var dt = DatabaseHelper.ExecuteQuery(sql, new SqlParameter("@id", topicID));
            if (dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];
            return new TopicDTO
            {
                TopicID = Convert.ToInt32(row["TopicID"]),
                TopicName = row["TopicName"].ToString() ?? "",
                TopicIcon = row["TopicIcon"].ToString() ?? "",
                StarsToUnlock = Convert.ToInt32(row["StarsToUnlock"]),
                ParentID = row["ParentID"] == DBNull.Value ? null : Convert.ToInt32(row["ParentID"]),
                SortOrder = Convert.ToInt32(row["SortOrder"])
            };
        }

        public int InsertTopic(TopicDTO topic)
        {
            const string sql = @"INSERT INTO Topics (TopicName, TopicIcon, StarsToUnlock, ParentID, SortOrder)
                                 VALUES (@name, @icon, @stars, @parentID, (SELECT ISNULL(MAX(SortOrder),0)+1 FROM Topics));
                                 SELECT SCOPE_IDENTITY();";
            return Convert.ToInt32(DatabaseHelper.ExecuteScalar(sql, new SqlParameter[]
                {
                new SqlParameter("@name", topic.TopicName),
                new SqlParameter("@icon", topic.TopicIcon),
                new SqlParameter("@stars", topic.StarsToUnlock),
                new SqlParameter("@parentID", (object?)topic.ParentID ?? DBNull.Value)}));
        }

        public bool UpdateTopic(TopicDTO topic)
        {
            const string sql = "UPDATE Topics SET TopicName = @name, TopicIcon = @icon, StarsToUnlock = @stars, ParentID = @parentID WHERE TopicID = @id";
            return DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter[]
                {
                new SqlParameter("@id", topic.TopicID),
                new SqlParameter("@name", topic.TopicName),
                new SqlParameter("@icon", topic.TopicIcon),
                new SqlParameter("@stars", topic.StarsToUnlock),
                new SqlParameter("@parentID", (object?)topic.ParentID ?? DBNull.Value)}) > 0;
        }

        public bool DeleteTopic(int topicID)
        {
            const string sql = "DELETE FROM Topics WHERE TopicID = @id";
            return DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter[] { new SqlParameter("@id", topicID) }) > 0;
        }

        public bool HasChildren(int topicID)
        {
            const string sql = "SELECT COUNT(1) FROM Topics WHERE ParentID = @id";
            return Convert.ToInt32(DatabaseHelper.ExecuteScalar(sql, new SqlParameter[] { new SqlParameter("@id", topicID) })) > 0;
        }
    }
}