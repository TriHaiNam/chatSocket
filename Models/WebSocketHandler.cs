using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace SocketWebServer
{
    public class WebSocketMessage
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;
        
        [JsonPropertyName("roomId")]
        public string RoomId { get; set; } = string.Empty;
        
        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;
        
        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;
        
        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; } = DateTime.Now;

    [JsonPropertyName("avatar")] 
    public string Avatar { get; set; } = string.Empty;
    }

    // Quản lý các kết nối WebSocket
    public class WebSocketHandler
    {
        private static WebSocketHandler? _instance;
        private static readonly object _lock = new object();
        
        // Lưu trữ tất cả các kết nối WebSocket đang hoạt động, theo clientId
        private readonly ConcurrentDictionary<string, WebSocket> _sockets;
        // Lưu trữ thông tin clientId nào đang ở phòng chat nào
        private readonly ConcurrentDictionary<string, string> _clientRooms;
        
        private WebSocketHandler()
        {
            _sockets = new ConcurrentDictionary<string, WebSocket>();
            _clientRooms = new ConcurrentDictionary<string, string>();
        }
        
        public static WebSocketHandler Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        _instance ??= new WebSocketHandler();
                    }
                }
                return _instance;
            }
        }
        
        // Thêm một kết nối WebSocket mới
        public void AddSocket(string clientId, WebSocket socket)
        {
            _sockets.TryAdd(clientId, socket);
            Console.WriteLine($"WebSocket connected: {clientId}");
        }
        
        // Cập nhật phòng chat cho client
        public void SetClientRoom(string clientId, string roomId)
        {
            _clientRooms.AddOrUpdate(clientId, roomId, (key, oldValue) => roomId);
        }
        
        // Xóa một kết nối WebSocket
        public void RemoveSocket(string clientId)
        {
            if (_sockets.TryRemove(clientId, out _))
            {
                _clientRooms.TryRemove(clientId, out _);
                Console.WriteLine($"WebSocket disconnected: {clientId}");
            }
        }
        
        // Gửi thông báo đến tất cả client trong một phòng chat
        public async Task BroadcastToRoomAsync(string roomId, WebSocketMessage message)
        {
            List<string> disconnectedClients = new List<string>();
            Console.WriteLine($"Broadcasting to room {roomId}: {message.Type} - {message.Content}");
            
            int clientCount = 0;
            foreach (var pair in _clientRooms)
            {
                string clientId = pair.Key;
                string clientRoomId = pair.Value;
                
                Console.WriteLine($"Checking client {clientId} in room {clientRoomId}");
                
                if (clientRoomId == roomId && _sockets.TryGetValue(clientId, out WebSocket? socket) && socket != null)
                {
                    clientCount++;
                    try
                    {
                        if (socket.State == WebSocketState.Open)
                        {
                            var options = new JsonSerializerOptions
                            {
                                PropertyNameCaseInsensitive = true
                            };
                            string json = JsonSerializer.Serialize(message, options);
                            Console.WriteLine($"Sending to client {clientId}: {json}");
                            byte[] buffer = Encoding.UTF8.GetBytes(json);
                            await socket.SendAsync(
                                new ArraySegment<byte>(buffer),
                                WebSocketMessageType.Text,
                                true,
                                CancellationToken.None
                            );
                            Console.WriteLine($"Message sent to client {clientId}");
                        }
                        else
                        {
                            Console.WriteLine($"Client {clientId} socket not open, state: {socket.State}");
                            disconnectedClients.Add(clientId);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error sending to client {clientId}: {ex.Message}");
                        disconnectedClients.Add(clientId);
                    }
                }
            }
            
            // Xóa các client đã ngắt kết nối
            foreach (var clientId in disconnectedClients)
            {
                RemoveSocket(clientId);
            }
        }
        
        // Gửi thông báo đến tất cả client
        public async Task BroadcastToAllAsync(WebSocketMessage message)
        {
            List<string> disconnectedClients = new List<string>();
            
            foreach (var pair in _sockets)
            {
                string clientId = pair.Key;
                WebSocket? socket = pair.Value;
                
                if (socket != null)
                {
                    try
                    {
                        if (socket.State == WebSocketState.Open)
                        {
                            var options = new JsonSerializerOptions
                            {
                                PropertyNameCaseInsensitive = true
                            };
                            string json = JsonSerializer.Serialize(message, options);
                            byte[] buffer = Encoding.UTF8.GetBytes(json);
                            await socket.SendAsync(
                                new ArraySegment<byte>(buffer),
                                WebSocketMessageType.Text,
                                true,
                                CancellationToken.None
                            );
                        }
                        else
                        {
                            disconnectedClients.Add(clientId);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error sending to client {clientId}: {ex.Message}");
                        disconnectedClients.Add(clientId);
                    }
                }
            }
            
            // Xóa các client đã ngắt kết nối
            foreach (var clientId in disconnectedClients)
            {
                RemoveSocket(clientId);
            }
        }
        
        // Gửi thông báo đến một client cụ thể
        public async Task SendToClientAsync(string clientId, WebSocketMessage message)
        {
            if (_sockets.TryGetValue(clientId, out WebSocket? socket) && socket != null)
            {
                try
                {
                    if (socket.State == WebSocketState.Open)
                    {
                        var options = new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        };
                        string json = JsonSerializer.Serialize(message, options);
                        byte[] buffer = Encoding.UTF8.GetBytes(json);
                        await socket.SendAsync(
                            new ArraySegment<byte>(buffer),
                            WebSocketMessageType.Text,
                            true,
                            CancellationToken.None
                        );
                    }
                    else
                    {
                        RemoveSocket(clientId);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error sending to client {clientId}: {ex.Message}");
                    RemoveSocket(clientId);
                }
            }
        }
        
        // Xử lý tin nhắn WebSocket đến
        public async Task HandleMessageAsync(string clientId, string message)
        {
            try
            {
                Console.WriteLine($"Received WebSocket message: {message}");
                
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                
                var wsMessage = JsonSerializer.Deserialize<WebSocketMessage>(message, options);
                
                if (wsMessage != null)
                {
                    Console.WriteLine($"Parsed message type: {wsMessage.Type}, from: {wsMessage.Username}, room: {wsMessage.RoomId}, content: {wsMessage.Content}");
                    
                    switch (wsMessage.Type)
                    {
                        case "join_room":
                            Console.WriteLine($"Client {clientId} joining room {wsMessage.RoomId}");
                            // Cập nhật phòng chat cho client
                            SetClientRoom(clientId, wsMessage.RoomId);
                            // Lấy avatar từ ActiveUsers nếu có
                            var joinUser = ActiveUsers.Instance.GetActiveUsers().FirstOrDefault(u => u.Username == wsMessage.Username);
                            string joinAvatar = joinUser?.Avatar ?? string.Empty;
                            if (string.IsNullOrEmpty(joinAvatar))
                            {
                                // gán avatar ngẫu nhiên nếu thiếu
                                joinAvatar = JsonStorage.Instance.GetRandomAvatarFilename();
                                if (!string.IsNullOrEmpty(joinAvatar) && joinUser != null)
                                {
                                    ActiveUsers.Instance.UpdateAvatar(joinUser.Id, joinAvatar);
                                }
                            }
                            
                            // Thông báo cho tất cả người dùng trong phòng có người mới tham gia
                            await BroadcastToRoomAsync(wsMessage.RoomId, new WebSocketMessage
                            {
                                Type = "user_joined",
                                RoomId = wsMessage.RoomId,
                                Username = wsMessage.Username,
                                Content = $"{wsMessage.Username} has joined the room",
                                Timestamp = DateTime.Now,
                                Avatar = joinAvatar
                            });
                            break;
                            
                        case "send_message":
                            Console.WriteLine($"Client {clientId} sending message in room {wsMessage.RoomId}: {wsMessage.Content}");
                            // Thêm tin nhắn vào cơ sở dữ liệu
                            var chatRoom = await JsonStorage.Instance.GetChatRoomByIdAsync(wsMessage.RoomId);
                            if (chatRoom != null)
                            {
                                // Lấy avatar hiện tại của user nếu có trong ActiveUsers
                                var activeUser = ActiveUsers.Instance.GetActiveUsers().FirstOrDefault(u => u.Username == wsMessage.Username);
                                string avatarFile = activeUser?.Avatar ?? string.Empty;
                                if (string.IsNullOrEmpty(avatarFile))
                                {
                                    avatarFile = JsonStorage.Instance.GetRandomAvatarFilename();
                                    if (!string.IsNullOrEmpty(avatarFile) && activeUser != null)
                                    {
                                        ActiveUsers.Instance.UpdateAvatar(activeUser.Id, avatarFile);
                                    }
                                }
                                chatRoom.AddMessage(new ChatMessage(wsMessage.Username, wsMessage.Content, avatarFile));
                                await JsonStorage.Instance.UpdateChatRoomAsync(chatRoom);
                                
                                Console.WriteLine($"Broadcasting message to room {wsMessage.RoomId}");
                                // Gửi tin nhắn tới tất cả người dùng trong phòng
                                await BroadcastToRoomAsync(wsMessage.RoomId, new WebSocketMessage
                                {
                                    Type = "new_message",
                                    RoomId = wsMessage.RoomId,
                                    Username = wsMessage.Username,
                                    Content = wsMessage.Content,
                                    Timestamp = DateTime.Now,
                                    Avatar = avatarFile
                                });
                                Console.WriteLine($"Broadcast complete for message in room {wsMessage.RoomId}");
                            }
                            else
                            {
                                Console.WriteLine($"Error: Chat room {wsMessage.RoomId} not found");
                            }
                            break;
                            
                        case "typing":
                            var typingUser = ActiveUsers.Instance.GetActiveUsers().FirstOrDefault(u => u.Username == wsMessage.Username);
                            string typingAvatar = typingUser?.Avatar ?? string.Empty;
                            if (string.IsNullOrEmpty(typingAvatar))
                            {
                                typingAvatar = JsonStorage.Instance.GetRandomAvatarFilename();
                                if (!string.IsNullOrEmpty(typingAvatar) && typingUser != null)
                                {
                                    ActiveUsers.Instance.UpdateAvatar(typingUser.Id, typingAvatar);
                                }
                            }
                            // Gửi trạng thái đang nhập đến tất cả người dùng trong phòng
                            await BroadcastToRoomAsync(wsMessage.RoomId, new WebSocketMessage
                            {
                                Type = "typing",
                                RoomId = wsMessage.RoomId,
                                Username = wsMessage.Username,
                                Content = wsMessage.Content,
                                Timestamp = DateTime.Now,
                                Avatar = typingAvatar
                            });
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error handling WebSocket message: {ex.Message}");
            }
        }
    }
}
