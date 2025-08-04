using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SocketWebServer
{
    public class WebSocketServer
    {
        private static WebSocketServer? _instance;
        private static readonly object _lock = new object();
        private readonly ConcurrentDictionary<string, ConcurrentDictionary<WebSocket, string>> _roomConnections;
        private readonly CancellationTokenSource _cancellationTokenSource;

        private WebSocketServer()
        {
            _roomConnections = new ConcurrentDictionary<string, ConcurrentDictionary<WebSocket, string>>();
            _cancellationTokenSource = new CancellationTokenSource();
        }

        public static WebSocketServer Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        _instance ??= new WebSocketServer();
                    }
                }
                return _instance;
            }
        }

        // Xử lý yêu cầu WebSocket từ HttpListener
        public async Task HandleWebSocketAsync(HttpListenerContext listenerContext, string roomId, string username)
        {
            if (!listenerContext.Request.IsWebSocketRequest)
            {
                listenerContext.Response.StatusCode = 400;
                listenerContext.Response.Close();
                return;
            }

            // Chấp nhận WebSocket connection
            HttpListenerWebSocketContext webSocketContext = await listenerContext.AcceptWebSocketAsync(null);
            WebSocket webSocket = webSocketContext.WebSocket;

            // Đảm bảo room tồn tại trong dictionary
            var roomConnections = _roomConnections.GetOrAdd(roomId, 
                _ => new ConcurrentDictionary<WebSocket, string>());

            // Thêm connection mới vào phòng
            roomConnections[webSocket] = username;

            try
            {
                // Gửi thông báo về việc người dùng tham gia
                await BroadcastToRoomAsync(roomId, $"system::{username} has joined the chat", webSocket);

                // Xử lý tin nhắn nhận được
                await ReceiveMessagesAsync(webSocket, roomId, username);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"WebSocket error: {ex.Message}");
            }
            finally
            {
                // Xóa connection khi người dùng ngắt kết nối
                if (_roomConnections.TryGetValue(roomId, out var connections))
                {
                    connections.TryRemove(webSocket, out _);

                    // Gửi thông báo người dùng rời phòng
                    await BroadcastToRoomAsync(roomId, $"system::{username} has left the chat");
                }

                // Đóng WebSocket nếu vẫn đang mở
                if (webSocket.State == WebSocketState.Open)
                    await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Connection closed", CancellationToken.None);
            }
        }

        // Xử lý tin nhắn từ client
        private async Task ReceiveMessagesAsync(WebSocket webSocket, string roomId, string username)
        {
            var buffer = new byte[4096];
            var chatRoom = await JsonStorage.Instance.GetChatRoomByIdAsync(roomId);

            while (webSocket.State == WebSocketState.Open)
            {
                WebSocketReceiveResult result = await webSocket.ReceiveAsync(
                    new ArraySegment<byte>(buffer), _cancellationTokenSource.Token);

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var message = Encoding.UTF8.GetString(buffer, 0, result.Count);

                    // Cập nhật phòng chat
                    if (chatRoom != null)
                    {
                        chatRoom.AddMessage(new ChatMessage(username, message));
                        await JsonStorage.Instance.UpdateChatRoomAsync(chatRoom);
                    }

                    // Định dạng tin nhắn: username::message
                    string formattedMessage = $"{username}::{message}";

                    // Gửi tin nhắn đến tất cả mọi người trong phòng
                    await BroadcastToRoomAsync(roomId, formattedMessage);
                }
                else if (result.MessageType == WebSocketMessageType.Close)
                {
                    break;
                }
            }
        }

        // Gửi tin nhắn đến tất cả client trong phòng (ngoại trừ người gửi nếu được chỉ định)
        public async Task BroadcastToRoomAsync(string roomId, string message, WebSocket? excludeSocket = null)
        {
            if (_roomConnections.TryGetValue(roomId, out var connections))
            {
                var messageBytes = Encoding.UTF8.GetBytes(message);
                var tasks = new List<Task>();

                foreach (var connection in connections)
                {
                    if (excludeSocket != null && connection.Key == excludeSocket)
                        continue;

                    if (connection.Key.State == WebSocketState.Open)
                    {
                        tasks.Add(connection.Key.SendAsync(
                            new ArraySegment<byte>(messageBytes),
                            WebSocketMessageType.Text,
                            true,
                            _cancellationTokenSource.Token));
                    }
                }

                if (tasks.Count > 0)
                    await Task.WhenAll(tasks);
            }
        }
    }
}