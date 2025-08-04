using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace SocketWebServer
{
    // Interface cho Builder pattern
    public interface IControllerBuilder
    {
        void BuildAndAddTo(WebRouter router);
    }

    // Builder cho HomeController
    public class HomeControllerBuilder : IControllerBuilder
    {
        public void BuildAndAddTo(WebRouter router)
        {
            // Đăng ký route GET /
            router.AddRoute("GET", "/", async (request, response) => {
                var student = await JsonStorage.Instance.GetStudentAsync();
                
                string html = await File.ReadAllTextAsync("wwwroot/index.html");
                html = html.Replace("{{id}}", student.Id)
                          .Replace("{{fullName}}", student.FullName)
                          .Replace("{{pcNumber}}", student.PCNumber);
                
                // Thêm danh sách người dùng đang trực tuyến
                var activeUsers = ActiveUsers.Instance.GetActiveUsers();
                
                StringBuilder usersHtml = new StringBuilder();
                usersHtml.AppendLine("<table class='users-table'>");
                usersHtml.AppendLine("<tr><th>Username</th><th>IP Address</th><th>Device Info</th><th>Last Activity</th></tr>");
                
                foreach (var user in activeUsers)
                {
                    // Lấy thông tin thiết bị từ User-Agent
                    string deviceInfo = GetDeviceInfo(user.UserAgent);
                    
                    usersHtml.AppendLine("<tr>");
                    usersHtml.AppendLine($"<td>{user.Username}</td>");
                    usersHtml.AppendLine($"<td>{user.IpAddress}</td>");
                    usersHtml.AppendLine($"<td>{deviceInfo}</td>");
                    usersHtml.AppendLine($"<td>{user.LastActivity:HH:mm:ss}</td>");
                    usersHtml.AppendLine("</tr>");
                }
                
                usersHtml.AppendLine("</table>");
                
                html = html.Replace("{{activeUsers}}", usersHtml.ToString());
                response.SetContent(html, "text/html");
            });
        }
        
        // Helper method to extract device info from user agent
        private string GetDeviceInfo(string userAgent)
        {
            if (string.IsNullOrEmpty(userAgent))
                return "Unknown";
                
            if (userAgent.Contains("Windows"))
                return "Windows";
            if (userAgent.Contains("Macintosh") || userAgent.Contains("Mac OS"))
                return "Mac OS";
            if (userAgent.Contains("Android"))
                return "Android";
            if (userAgent.Contains("iPhone") || userAgent.Contains("iPad"))
                return "iOS";
            if (userAgent.Contains("Linux"))
                return "Linux";
                
            return "Other";
        }
    }

    // Builder cho LoginController
    public class LoginControllerBuilder : IControllerBuilder
    {
        public void BuildAndAddTo(WebRouter router)
        {
            // Đăng ký route GET /login
            router.AddRoute("GET", "/login", async (request, response) => {
                string html = await File.ReadAllTextAsync("wwwroot/login.html");
                html = html.Replace("{{error}}", ""); // Không hiển thị lỗi khi mới vào trang
                response.SetContent(html, "text/html");
            });
            
            // Đăng ký route POST /login
            router.AddRoute("POST", "/login", async (request, response) => {
                string username = request.FormData.ContainsKey("username") ? request.FormData["username"] : "";
                string password = request.FormData.ContainsKey("password") ? request.FormData["password"] : "";
                
                var user = await JsonStorage.Instance.AuthenticateAsync(username, password);
                
                if (user != null)
                {
                    // Tạo một token đơn giản
                    string token = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{DateTime.Now.Ticks}"));
                    response.SetCookie("auth_token", token, 1);
                    
                    // Cập nhật tên người dùng trong danh sách người dùng hoạt động
                    if (!string.IsNullOrEmpty(request.ClientId))
                    {
                        ActiveUsers.Instance.UpdateUsername(request.ClientId, username);
                    }
                    
                    response.Redirect("/chat");
                }
                else
                {
                    string html = await File.ReadAllTextAsync("wwwroot/login.html");
                    html = html.Replace("{{error}}", "<div class='error'>Login failed. Invalid username or password.</div>");
                    response.SetContent(html, "text/html");
                }
            });
        }
    }

    // Builder cho RegisterController
    public class RegisterControllerBuilder : IControllerBuilder
    {
        public void BuildAndAddTo(WebRouter router)
        {
            // Đăng ký route GET /register
            router.AddRoute("GET", "/register", async (request, response) => {
                string html = await File.ReadAllTextAsync("wwwroot/register.html");
                html = html.Replace("{{message}}", ""); // Không hiển thị thông báo khi mới vào trang
                response.SetContent(html, "text/html");
            });
            
            // Đăng ký route POST /register
            router.AddRoute("POST", "/register", async (request, response) => {
                string username = request.FormData.ContainsKey("username") ? request.FormData["username"] : "";
                string password = request.FormData.ContainsKey("password") ? request.FormData["password"] : "";
                string confirmPassword = request.FormData.ContainsKey("confirmPassword") ? request.FormData["confirmPassword"] : "";
                
                string html = await File.ReadAllTextAsync("wwwroot/register.html");
                
                // Kiểm tra các trường dữ liệu
                if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                {
                    html = html.Replace("{{message}}", "<div class='error'>Please fill in all fields.</div>");
                    response.SetContent(html, "text/html");
                    return;
                }
                
                if (password != confirmPassword)
                {
                    html = html.Replace("{{message}}", "<div class='error'>Passwords do not match.</div>");
                    response.SetContent(html, "text/html");
                    return;
                }
                
                // Kiểm tra xem username đã tồn tại chưa
                if (await JsonStorage.Instance.UserExistsAsync(username))
                {
                    html = html.Replace("{{message}}", "<div class='error'>Username already exists. Please choose another one.</div>");
                    response.SetContent(html, "text/html");
                    return;
                }
                
                // Đăng ký người dùng mới
                bool success = await JsonStorage.Instance.RegisterUserAsync(username, password);
                
                if (success)
                {
                    html = html.Replace("{{message}}", "<div class='success'>Registration successful! You can now <a href='/login'>login</a>.</div>");
                    response.SetContent(html, "text/html");
                }
                else
                {
                    html = html.Replace("{{message}}", "<div class='error'>Registration failed. Please try again.</div>");
                    response.SetContent(html, "text/html");
                }
            });
        }
    }

    // Builder cho ChatController
    public class ChatControllerBuilder : IControllerBuilder
    {
        public void BuildAndAddTo(WebRouter router)
        {
            // Đăng ký route GET /chat
            router.AddRoute("GET", "/chat", async (request, response) => {
                // Kiểm tra người dùng đã đăng nhập chưa
                if (!request.Cookies.ContainsKey("auth_token"))
                {
                    response.Redirect("/login");
                    return;
                }
                
                var chatRooms = await JsonStorage.Instance.GetChatRoomsAsync();
                
                // Kiểm tra và cập nhật trạng thái của chat rooms
                foreach (var room in chatRooms)
                {
                    room.ClearMessagesIfOffline();
                }
                
                await JsonStorage.Instance.SaveChatRoomsAsync(chatRooms);
                
                string html = await File.ReadAllTextAsync("wwwroot/chat.html");
                
                // Tạo danh sách các phòng chat
                StringBuilder roomListHtml = new StringBuilder();
                foreach (var room in chatRooms)
                {
                    string status = room.IsOnline() ? "online" : "offline";
                    roomListHtml.AppendLine($"<li class='{status}'><a href='/chat/{room.Id}'>{room.Name}</a> <span class='status'>({status})</span></li>");
                }
                
                // Lấy username từ token
                string username = "Anonymous";
                if (request.Cookies.ContainsKey("auth_token"))
                {
                    string token = request.Cookies["auth_token"];
                    string decodedToken = Encoding.UTF8.GetString(Convert.FromBase64String(token));
                    username = decodedToken.Split(':')[0];
                }
                
                // Sử dụng template chung nhưng với nội dung mặc định
                html = html.Replace("{{roomList}}", roomListHtml.ToString())
                          .Replace("{{roomName}}", "Select a chat room")
                          .Replace("{{messages}}", "<div class='empty-messages'>Select a room to start chatting</div>")
                          .Replace("{{messageForm}}", "") // Không hiển thị form khi chưa chọn phòng
                          .Replace("{{username}}", username) // Thêm username để sử dụng trong WebSocket
                          .Replace("{{clientId}}", request.ClientId); // Thêm clientId để sử dụng trong WebSocket
                
                response.SetContent(html, "text/html");
            });
            
            // Đăng ký route GET /chat/:id
            router.AddRoute("GET", "/chat/:id", async (request, response) => {
                // Kiểm tra người dùng đã đăng nhập chưa
                if (!request.Cookies.ContainsKey("auth_token"))
                {
                    response.Redirect("/login");
                    return;
                }
                
                string roomId = request.QueryParams["id"];
                var chatRoom = await JsonStorage.Instance.GetChatRoomByIdAsync(roomId);
                
                if (chatRoom == null)
                {
                    response.StatusCode = 404;
                    response.SetContent("<h1>404 - Chat Room Not Found</h1>", "text/html");
                    return;
                }
                
                // Đọc template HTML
                string html = await File.ReadAllTextAsync("wwwroot/chat.html");
                
                // Tạo danh sách các phòng chat (sidebar)
                StringBuilder roomListHtml = new StringBuilder();
                var chatRooms = await JsonStorage.Instance.GetChatRoomsAsync();
                foreach (var room in chatRooms)
                {
                    string status = room.IsOnline() ? "online" : "offline";
                    string activeClass = room.Id == roomId ? " active" : "";
                    roomListHtml.AppendLine($"<li class='{status}{activeClass}'><a href='/chat/{room.Id}'>{room.Name}</a> <span class='status'>({status})</span></li>");
                }
                
                // Tạo nội dung tin nhắn
                StringBuilder messagesHtml = new StringBuilder();
                if (chatRoom.Messages.Count > 0)
                {
                    foreach (var msg in chatRoom.Messages)
                    {
                        messagesHtml.AppendLine($"<div class='message'><span class='username'>{msg.Username}:</span> <span class='text'>{msg.Message}</span><span class='time'>{msg.Time:HH:mm:ss}</span></div>");
                    }
                }
                else
                {
                    messagesHtml.AppendLine("<div class='empty-messages'>No messages yet. Start the conversation!</div>");
                }
                
                // Lấy username từ token
                string username = "Anonymous";
                if (request.Cookies.ContainsKey("auth_token"))
                {
                    string token = request.Cookies["auth_token"];
                    string decodedToken = Encoding.UTF8.GetString(Convert.FromBase64String(token));
                    username = decodedToken.Split(':')[0];
                }
                
                // Tạo form gửi tin nhắn
                string messageFormHtml = $@"
                <form class='message-form' id='message-form'>
                    <input type='text' name='message' id='message-input' class='message-input' placeholder='Type your message...' required>
                    <button type='submit' class='send-button'>Send</button>
                </form>";
                
                html = html.Replace("{{roomList}}", roomListHtml.ToString())
                          .Replace("{{roomName}}", chatRoom.Name)
                          .Replace("{{messages}}", messagesHtml.ToString())
                          .Replace("{{messageForm}}", messageFormHtml)
                          .Replace("{{username}}", username) // Thêm username để sử dụng trong WebSocket
                          .Replace("{{clientId}}", request.ClientId) // Thêm clientId để sử dụng trong WebSocket
                          .Replace("{{roomId}}", roomId); // Thêm roomId để sử dụng trong WebSocket
                
                response.SetContent(html, "text/html");
            });
            
            // Đăng ký route POST /chat/:id
            router.AddRoute("POST", "/chat/:id", async (request, response) => {
                // Kiểm tra người dùng đã đăng nhập chưa
                if (!request.Cookies.ContainsKey("auth_token"))
                {
                    response.Redirect("/login");
                    return;
                }
                
                string roomId = request.QueryParams["id"];
                string message = request.FormData.ContainsKey("message") ? request.FormData["message"] : "";
                
                if (string.IsNullOrWhiteSpace(message))
                {
                    response.Redirect($"/chat/{roomId}");
                    return;
                }
                
                // Lấy username từ token
                string username = "Anonymous";
                if (request.Cookies.ContainsKey("auth_token"))
                {
                    string token = request.Cookies["auth_token"];
                    string decodedToken = Encoding.UTF8.GetString(Convert.FromBase64String(token));
                    username = decodedToken.Split(':')[0];
                }
                
                var chatRoom = await JsonStorage.Instance.GetChatRoomByIdAsync(roomId);
                
                if (chatRoom != null)
                {
                    var chatMessage = new ChatMessage(username, message);
                    chatRoom.AddMessage(chatMessage);
                    await JsonStorage.Instance.UpdateChatRoomAsync(chatRoom);
                    
                    // Gửi tin nhắn realtime đến tất cả người dùng trong phòng
                    await WebSocketHandler.Instance.BroadcastToRoomAsync(roomId, new WebSocketMessage
                    {
                        Type = "new_message",
                        RoomId = roomId,
                        Username = username,
                        Content = message,
                        Timestamp = DateTime.Now
                    });
                }
                
                response.Redirect($"/chat/{roomId}");
            });
            
            // Thêm API để cập nhật trạng thái phòng chat
            router.AddRoute("GET", "/api/chatrooms/status", async (request, response) => {
                var chatRooms = await JsonStorage.Instance.GetChatRoomsAsync();
                
                var roomStatuses = chatRooms.Select(room => new {
                    id = room.Id,
                    name = room.Name,
                    online = room.IsOnline()
                }).ToList();
                
                string json = JsonSerializer.Serialize(roomStatuses);
                response.SetContent(json, "application/json");
            });
            
            // Thêm API để lấy danh sách người dùng đang hoạt động
            router.AddRoute("GET", "/api/users/active", async (request, response) => {
                var activeUsers = ActiveUsers.Instance.GetActiveUsers();
                
                var usersList = activeUsers.Select(user => new {
                    username = user.Username,
                    lastActivity = user.LastActivity
                }).ToList();
                
                string json = JsonSerializer.Serialize(usersList);
                response.SetContent(json, "application/json");
            });
            
            // Đăng ký WebSocket route
            router.AddWebSocketRoute("/ws/chat", async (request, webSocket) => {
                string clientId = request.ClientId;
                
                // Thêm socket mới vào WebSocketHandler
                WebSocketHandler.Instance.AddSocket(clientId, webSocket);
                
                var buffer = new byte[4096];
                var receiveResult = await webSocket.ReceiveAsync(
                    new ArraySegment<byte>(buffer), CancellationToken.None);
                
                try
                {
                    while (!receiveResult.CloseStatus.HasValue)
                    {
                        // Xử lý tin nhắn nhận được
                        string message = Encoding.UTF8.GetString(buffer, 0, receiveResult.Count);
                        
                        // Xử lý tin nhắn
                        await WebSocketHandler.Instance.HandleMessageAsync(clientId, message);
                        
                        // Nhận tin nhắn tiếp theo
                        receiveResult = await webSocket.ReceiveAsync(
                            new ArraySegment<byte>(buffer), CancellationToken.None);
                    }
                    
                    // Đóng kết nối
                    await webSocket.CloseAsync(
                        receiveResult.CloseStatus.Value,
                        receiveResult.CloseStatusDescription,
                        CancellationToken.None);
                    
                    // Xóa socket khỏi danh sách
                    WebSocketHandler.Instance.RemoveSocket(clientId);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"WebSocket error: {ex.Message}");
                    WebSocketHandler.Instance.RemoveSocket(clientId);
                }
            });
        }
    }
}