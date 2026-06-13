using System;
using System.Data;
using WordQuest.DAL;
using WordQuest.DTO;

namespace WordQuest.BUS
{
    public class TopicBUS
    {
        private readonly TopicDAL _topicDAL = new();

        public DataTable GetAllTopics() => _topicDAL.GetAllTopics();

        public DataTable GetParentTopics() => _topicDAL.GetParentTopics();

        public DataTable GetChildTopics(int parentID) => _topicDAL.GetChildTopics(parentID);

        public TopicDTO? GetTopicByID(int topicID) => _topicDAL.GetTopicByID(topicID);

        public int AddTopic(TopicDTO topic)
        {
            if (string.IsNullOrWhiteSpace(topic.TopicName))
                throw new Exception("Tên chủ đề không được để trống!");
            if (topic.StarsToUnlock < 0)
                throw new Exception("Số sao yêu cầu không hợp lệ!");

            return _topicDAL.InsertTopic(topic);
        }

        public bool UpdateTopic(TopicDTO topic)
        {
            if (topic.TopicID <= 0)
                throw new Exception("ID chủ đề không hợp lệ!");
            if (string.IsNullOrWhiteSpace(topic.TopicName))
                throw new Exception("Tên chủ đề không được để trống!");

            return _topicDAL.UpdateTopic(topic);
        }

        public bool DeleteTopic(int topicID)
        {
            if (topicID <= 0)
                throw new Exception("ID chủ đề không hợp lệ!");
            if (_topicDAL.HasChildren(topicID))
                throw new Exception("Chủ đề này có chủ đề con! Vui lòng xóa chủ đề con trước.");

            return _topicDAL.DeleteTopic(topicID);
        }
    }
}