using System;

namespace SocketWebServer
{
    public class ChatMessage
    {
        public string Username { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DateTime Time { get; set; }
    public string Avatar { get; set; } = string.Empty;
        
        public ChatMessage() 
        {
            Time = DateTime.Now;
        }
        
        public ChatMessage(string username, string message)
        {
            Username = username;
            Message = message;
            Time = DateTime.Now;
        }

        public ChatMessage(string username, string message, string avatar)
        {
            Username = username;
            Message = message;
            Avatar = avatar;
            Time = DateTime.Now;
        }
    }

    public class ChatRoom
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public List<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
        public DateTime LastActivity { get; set; }
        
        public ChatRoom()
        {
            LastActivity = DateTime.Now;
        }
        
        public ChatRoom(string id, string name)
        {
            Id = id;
            Name = name;
            Messages = new List<ChatMessage>();
            LastActivity = DateTime.Now;
        }
        
        public bool IsOnline()
        {
            // Phòng chat online nếu có hoạt động trong 3 phút gần đây
            return (DateTime.Now - LastActivity).TotalMinutes <= 3;
        }
        
        public void AddMessage(ChatMessage message)
        {
            Messages.Add(message);
            LastActivity = DateTime.Now;
        }
        
        public void ClearMessagesIfOffline()
        {
            if (!IsOnline())
            {
                Messages.Clear();
            }
        }
    }
}