using System;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading.Tasks;

namespace SocketWebServer
{
    public class WebSocketMiddleware
    {
        public static async Task HandleWebSocketRequestAsync(HttpListenerContext context)
        {
            if (context == null)
                return;
                
            string path = context.Request.Url?.AbsolutePath ?? string.Empty;
            
            if (path.StartsWith("/ws/chat/"))
            {
                // Lấy ID phòng từ đường dẫn /ws/chat/{roomId}
                string roomId = path.Substring("/ws/chat/".Length);
                
                // Lấy username từ cookie nếu có
                string username = "Anonymous";
                string? cookieHeader = context.Request.Headers["Cookie"];
                
                if (!string.IsNullOrEmpty(cookieHeader))
                {
                    var cookies = cookieHeader.Split(';');
                    foreach (var cookie in cookies)
                    {
                        var parts = cookie.Trim().Split('=');
                        if (parts.Length == 2 && parts[0] == "auth_token")
                        {
                            try
                            {
                                string token = parts[1];
                                string decodedToken = Encoding.UTF8.GetString(Convert.FromBase64String(token));
                                username = decodedToken.Split(':')[0];
                            }
                            catch { }
                        }
                    }
                }
                
                // Kiểm tra xem phòng có tồn tại không
                var chatRoom = await JsonStorage.Instance.GetChatRoomByIdAsync(roomId);
                if (chatRoom != null)
                {
                    // Xử lý WebSocket
                    await WebSocketServer.Instance.HandleWebSocketAsync(context, roomId, username);
                    return;
                }
            }
            
            // Nếu không phải request WebSocket hợp lệ
            context.Response.StatusCode = 400;
            context.Response.Close();
        }
    }
}