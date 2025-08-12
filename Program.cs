using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Net.WebSockets;
using System.Threading;

namespace SocketWebServer
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Starting Socket Web Server...");
            
            // Khởi tạo và chạy server
            Server server = new Server(5000);
            await server.StartAsync();
            
            Console.WriteLine("Server running at http://localhost:5000/");
            Console.WriteLine("Press any key to stop the server...");
            Console.ReadKey();
        }
    }

    // Lớp Server cơ bản để xử lý kết nối socket
    public class Server
    {
        private TcpListener _listener;
        private bool _isRunning = false;
        private readonly int _port;
        
        // Tạo router để quản lý các route
        private readonly WebRouter _router;

        public Server(int port)
        {
            _port = port;
            _listener = new TcpListener(IPAddress.Any, _port);
            _router = new WebRouter();
            
            // Đăng ký các route
            RegisterRoutes();
            
            // Đăng ký các route WebSocket
            RegisterWebSocketRoutes();
        }

        private void RegisterRoutes()
        {
            // Sử dụng Builder pattern để thêm controller vào router
            new HomeControllerBuilder().BuildAndAddTo(_router);
            new LoginControllerBuilder().BuildAndAddTo(_router);
            new RegisterControllerBuilder().BuildAndAddTo(_router);
            new ChatControllerBuilder().BuildAndAddTo(_router);
        }
        
        private void RegisterWebSocketRoutes()
        {
            // Đăng ký WebSocket route cho chat
            _router.AddWebSocketRoute("/ws/chat", async (request, webSocket) => {
                string clientId = request.ClientId;
                
                // Thêm kết nối WebSocket vào quản lý
                WebSocketHandler.Instance.AddSocket(clientId, webSocket);
                
                // Xử lý các tin nhắn từ client
                try
                {
                    byte[] buffer = new byte[4096];
                    while (webSocket.State == WebSocketState.Open)
                    {
                        var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                        
                        if (result.MessageType == WebSocketMessageType.Text)
                        {
                            string message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                            await WebSocketHandler.Instance.HandleMessageAsync(clientId, message);
                        }
                        else if (result.MessageType == WebSocketMessageType.Close)
                        {
                            await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Connection closed by client", CancellationToken.None);
                            WebSocketHandler.Instance.RemoveSocket(clientId);
                            break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"WebSocket error: {ex.Message}");
                    WebSocketHandler.Instance.RemoveSocket(clientId);
                }
            });
        }

        public async Task StartAsync()
        {
            if (_isRunning)
                return;

            _isRunning = true;
            _listener.Start();

            try
            {
                while (_isRunning)
                {
                    Console.WriteLine("Waiting for connection...");
                    TcpClient client = await _listener.AcceptTcpClientAsync();
                    Console.WriteLine("Client connected!");

                    // Xử lý client trong một task riêng
                    _ = Task.Run(() => HandleClientAsync(client));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Server error: {ex.Message}");
            }
            finally
            {
                _listener.Stop();
                _isRunning = false;
            }
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            using (client)
            using (NetworkStream stream = client.GetStream())
            {
                try
                {
                    // Đọc request
                    byte[] buffer = new byte[4096];
                    int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                    string request = Encoding.UTF8.GetString(buffer, 0, bytesRead);
    
                    // Phân tích request và tạo đối tượng HttpRequest
                    HttpRequest httpRequest = HttpParser.Parse(request);
                    
                    // Lấy địa chỉ IP của client
                    string ipAddress = ((IPEndPoint)client.Client.RemoteEndPoint).Address.ToString();
                    httpRequest.ClientIpAddress = ipAddress;
                    
                    // Tạo hoặc lấy ClientId từ cookie
                    if (!httpRequest.Cookies.ContainsKey("client_id"))
                    {
                        // Tạo một ClientId mới nếu chưa có
                        httpRequest.ClientId = Guid.NewGuid().ToString();
                    }
                    else
                    {
                        httpRequest.ClientId = httpRequest.Cookies["client_id"];
                    }
    
                    // Kiểm tra xem đây có phải là yêu cầu WebSocket không
                    if (httpRequest.IsWebSocketRequest && _router.IsWebSocketRoute(httpRequest.Path))
                    {
                        await HandleWebSocketRequestAsync(client, httpRequest);
                        return;
                    }
                    
                    // Tạo đối tượng phản hồi
                    HttpResponse httpResponse = new HttpResponse();
                    
                    // Đặt cookie client_id nếu chưa có
                    if (!httpRequest.Cookies.ContainsKey("client_id"))
                    {
                        httpResponse.SetCookie("client_id", httpRequest.ClientId, 30);
                    }
                    
                    // Thêm hoặc cập nhật người dùng đang hoạt động
                    ActiveUsers.Instance.AddOrUpdate(
                        httpRequest.ClientId,
                        ipAddress,
                        httpRequest.UserAgent
                    );
                    
                    // Cập nhật username nếu đã đăng nhập
                    if (httpRequest.Cookies.ContainsKey("auth_token"))
                    {
                        string token = httpRequest.Cookies["auth_token"];
                        string decodedToken = Encoding.UTF8.GetString(Convert.FromBase64String(token));
                        string username = decodedToken.Split(':')[0];
                        ActiveUsers.Instance.UpdateUsername(httpRequest.ClientId, username);
                    }
    
                    // Xử lý request thông qua router
                    await _router.RouteAsync(httpRequest, httpResponse);
    
                    // Gửi phản hồi
                    if (httpResponse.HasBinaryBody && httpResponse.BinaryBody != null)
                    {
                        byte[] headerBytes = Encoding.UTF8.GetBytes(httpResponse.ToString());
                        await stream.WriteAsync(headerBytes, 0, headerBytes.Length);
                        await stream.WriteAsync(httpResponse.BinaryBody, 0, httpResponse.BinaryBody.Length);
                    }
                    else
                    {
                        byte[] responseData = Encoding.UTF8.GetBytes(httpResponse.ToString());
                        await stream.WriteAsync(responseData, 0, responseData.Length);
                    }
                    
                    // Dọn dẹp người dùng không hoạt động
                    ActiveUsers.Instance.CleanupInactiveUsers();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error handling client request: {ex.Message}");
                    // Trả về lỗi 500 Internal Server Error
                    string errorResponse = "HTTP/1.1 500 Internal Server Error\r\nContent-Type: text/html\r\n\r\n<h1>500 - Internal Server Error</h1><p>Something went wrong on the server.</p>";
                    byte[] errorData = Encoding.UTF8.GetBytes(errorResponse);
                    await stream.WriteAsync(errorData, 0, errorData.Length);
                }
            }
        }
        
        // Xử lý yêu cầu WebSocket
        private async Task HandleWebSocketRequestAsync(TcpClient client, HttpRequest httpRequest)
        {
            try
            {
                // Lấy WebSocket handler
                var webSocketHandler = _router.GetWebSocketHandler(httpRequest.Path);
                if (webSocketHandler == null)
                {
                    throw new Exception("WebSocket handler not found");
                }
                
                // Gửi phản hồi WebSocket handshake
                string key = httpRequest.Headers["Sec-WebSocket-Key"];
                string acceptKey = ComputeWebSocketAcceptKey(key);
                
                string handshakeResponse = 
                    "HTTP/1.1 101 Switching Protocols\r\n" +
                    "Upgrade: websocket\r\n" +
                    "Connection: Upgrade\r\n" +
                    $"Sec-WebSocket-Accept: {acceptKey}\r\n\r\n";
                
                byte[] responseData = Encoding.UTF8.GetBytes(handshakeResponse);
                await client.GetStream().WriteAsync(responseData, 0, responseData.Length);
                
                // Chuyển đổi TcpClient thành WebSocket
                var webSocket = WebSocket.CreateFromStream(client.GetStream(), true, null, TimeSpan.FromMinutes(30));
                
                // Gọi handler xử lý WebSocket
                await webSocketHandler(httpRequest, webSocket);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error handling WebSocket request: {ex.Message}");
                string errorResponse = "HTTP/1.1 500 Internal Server Error\r\nContent-Type: text/html\r\n\r\n<h1>500 - Internal Server Error</h1><p>WebSocket error: " + ex.Message + "</p>";
                byte[] errorData = Encoding.UTF8.GetBytes(errorResponse);
                await client.GetStream().WriteAsync(errorData, 0, errorData.Length);
            }
        }
        
        // Tính toán Sec-WebSocket-Accept key
        private string ComputeWebSocketAcceptKey(string secWebSocketKey)
        {
            const string webSocketGuid = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";
            string concatenated = secWebSocketKey + webSocketGuid;
            byte[] sha1Hash = System.Security.Cryptography.SHA1.Create().ComputeHash(Encoding.UTF8.GetBytes(concatenated));
            return Convert.ToBase64String(sha1Hash);
        }
    }
}