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
                        if (!string.IsNullOrEmpty(user.Avatar))
                        {
                            ActiveUsers.Instance.UpdateAvatar(request.ClientId, user.Avatar);
                        }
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
            // API: list available avatar images from /img
            router.AddRoute("GET", "/api/assets/img", async (request, response) => {
                var list = JsonStorage.Instance.ListImgFiles().ToList();
                string json = JsonSerializer.Serialize(list);
                response.SetContent(json, "application/json");
                await Task.CompletedTask;
            });

            // API: list available background images from /chatimg
            router.AddRoute("GET", "/api/assets/chatimg", async (request, response) => {
                var list = JsonStorage.Instance.ListChatBgFiles().ToList();
                string json = JsonSerializer.Serialize(list);
                response.SetContent(json, "application/json");
                await Task.CompletedTask;
            });

            // API: set avatar for current user (must be logged in)
            router.AddRoute("POST", "/api/me/avatar", async (request, response) => {
                if (!request.Cookies.ContainsKey("auth_token")) { response.StatusCode = 401; response.SetContent("Unauthorized", "text/plain"); return; }
                string token = request.Cookies["auth_token"]; string decoded = Encoding.UTF8.GetString(Convert.FromBase64String(token)); string username = decoded.Split(':')[0];
                string file = request.FormData.ContainsKey("file") ? request.FormData["file"] : string.Empty;
                if (string.IsNullOrWhiteSpace(file)) { response.StatusCode = 400; response.SetContent("file required", "text/plain"); return; }
                bool ok = await JsonStorage.Instance.SetUserAvatarAsync(username, file);
                if (ok)
                {
                    if (!string.IsNullOrEmpty(request.ClientId)) ActiveUsers.Instance.UpdateAvatar(request.ClientId, file);
                    response.SetContent("{\"ok\":true}", "application/json");
                }
                else
                {
                    response.StatusCode = 400; response.SetContent("{\"ok\":false}", "application/json");
                }
            });

            // API: set chat background image (cookie)
            router.AddRoute("POST", "/api/me/chatbg", async (request, response) => {
                string file = request.FormData.ContainsKey("file") ? request.FormData["file"] : string.Empty;
                if (string.IsNullOrWhiteSpace(file)) { response.StatusCode = 400; response.SetContent("file required", "text/plain"); return; }
                // process to a 16:9 resized jpg under chatimg/processed and store relative path in cookie
                // Normalize filename (remove any path) and process
                string safeFile = Path.GetFileName(file);
                var processedRel = JsonStorage.Instance.ProcessBackground(safeFile, 1600, 900);
                var toStore = string.IsNullOrEmpty(processedRel) ? safeFile : processedRel; // fallback to original if processing failed
                response.SetCookie("chat_bg", Uri.EscapeDataString(toStore), 30, false);
                response.SetContent("{\"ok\":true}", "application/json");
                await Task.CompletedTask;
            });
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
                // Lấy username
                string username = "Anonymous";
                if (request.Cookies.ContainsKey("auth_token"))
                {
                    string token = request.Cookies["auth_token"];
                    string decodedToken = Encoding.UTF8.GetString(Convert.FromBase64String(token));
                    username = decodedToken.Split(':')[0];
                }
                // Chọn theme: ưu tiên query ?theme=..., sau đó cookie chat_theme
                string theme = "light";
                if (request.QueryParams.ContainsKey("theme")) theme = request.QueryParams["theme"]; else if (request.Cookies.ContainsKey("chat_theme")) theme = request.Cookies["chat_theme"];
                // Ghi cookie nếu có query
                if (request.QueryParams.ContainsKey("theme"))
                {
                    response.SetCookie("chat_theme", theme, 30, false);
                }
                string bg = request.Cookies.ContainsKey("chat_bg") ? Uri.UnescapeDataString(request.Cookies["chat_bg"]) : string.Empty;
                var html = new Patterns.Builders.ChatPageBuilder()
                    .WithTheme(theme)
                    .WithBackground(bg)
                    .WithRooms(chatRooms)
                    .WithUser(username)
                    .WithClient(request.ClientId)
                    .ShowForm(false)
                    .Build();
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

                // Đảm bảo tuân thủ yêu cầu: nếu phòng ở trạng thái offline thì xoá lịch sử
                bool wasOffline = !chatRoom.IsOnline() && chatRoom.Messages.Count > 0;
                if (wasOffline)
                {
                    chatRoom.ClearMessagesIfOffline();
                    await JsonStorage.Instance.UpdateChatRoomAsync(chatRoom);
                }
                
                // Lấy theme: ưu tiên query rồi cookie
                string theme = "light";
                if (request.QueryParams.ContainsKey("theme")) theme = request.QueryParams["theme"]; else if (request.Cookies.ContainsKey("chat_theme")) theme = request.Cookies["chat_theme"];
                if (request.QueryParams.ContainsKey("theme"))
                {
                    response.SetCookie("chat_theme", theme, 30, false);
                }
                // Lấy username
                string username = "Anonymous";
                if (request.Cookies.ContainsKey("auth_token"))
                {
                    string token = request.Cookies["auth_token"];
                    string decodedToken = Encoding.UTF8.GetString(Convert.FromBase64String(token));
                    username = decodedToken.Split(':')[0];
                }
                var allRooms = await JsonStorage.Instance.GetChatRoomsAsync();
                string bg2 = request.Cookies.ContainsKey("chat_bg") ? Uri.UnescapeDataString(request.Cookies["chat_bg"]) : string.Empty;
                var html = new Patterns.Builders.ChatPageBuilder()
                    .WithTheme(theme)
                    .WithBackground(bg2)
                    .WithRooms(allRooms)
                    .WithActive(chatRoom)
                    .WithUser(username)
                    .WithClient(request.ClientId)
                    .ShowForm(true)
                    .Build();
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
                await Task.CompletedTask; // tránh cảnh báo phương thức async không có await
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