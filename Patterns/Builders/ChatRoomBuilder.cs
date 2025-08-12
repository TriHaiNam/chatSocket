using SocketWebServer;

namespace Patterns.Builders
{
    // Builder pattern cho ChatRoom (dễ mở rộng thêm thuộc tính cấu hình sau này)
    public class ChatRoomBuilder
    {
        private string _id = string.Empty;
        private string _name = string.Empty;
        private readonly List<ChatMessage> _messages = new();

        public ChatRoomBuilder WithId(string id)
        {
            _id = id; return this;
        }
        public ChatRoomBuilder Named(string name)
        {
            _name = name; return this;
        }
        public ChatRoomBuilder AddMessage(string username, string message)
        {
            _messages.Add(new ChatMessage(username, message));
            return this;
        }
        public ChatRoom Build()
        {
            var room = new ChatRoom(_id, _name);
            foreach (var m in _messages) room.Messages.Add(m);
            return room;
        }
    }
}
