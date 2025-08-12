using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Net.WebSockets;

namespace SocketWebServer
{
    // Đại diện cho một handler xử lý một route cụ thể
    public delegate Task RouteHandlerDelegate(HttpRequest request, HttpResponse response);
    
    // Đại diện cho một handler xử lý một WebSocket route
    public delegate Task WebSocketHandlerDelegate(HttpRequest request, WebSocket webSocket);

    // Lớp WebRouter định tuyến các request đến handler tương ứng
    public class WebRouter
    {
        private Dictionary<string, Dictionary<string, RouteHandlerDelegate>> _routes;
        private Dictionary<string, WebSocketHandlerDelegate> _webSocketRoutes;
        
        public WebRouter()
        {
            _routes = new Dictionary<string, Dictionary<string, RouteHandlerDelegate>>(StringComparer.OrdinalIgnoreCase);
            _routes["GET"] = new Dictionary<string, RouteHandlerDelegate>(StringComparer.OrdinalIgnoreCase);
            _routes["POST"] = new Dictionary<string, RouteHandlerDelegate>(StringComparer.OrdinalIgnoreCase);
            
            // Thêm dictionary cho WebSocket routes
            _webSocketRoutes = new Dictionary<string, WebSocketHandlerDelegate>(StringComparer.OrdinalIgnoreCase);
        }
        
        public void AddRoute(string method, string path, RouteHandlerDelegate handler)
        {
            if (!_routes.ContainsKey(method))
            {
                _routes[method] = new Dictionary<string, RouteHandlerDelegate>(StringComparer.OrdinalIgnoreCase);
            }
            
            _routes[method][path] = handler;
            Console.WriteLine($"Route registered: {method} {path}");
        }
        
        // Thêm phương thức để đăng ký WebSocket route
        public void AddWebSocketRoute(string path, WebSocketHandlerDelegate handler)
        {
            _webSocketRoutes[path] = handler;
            Console.WriteLine($"WebSocket route registered: {path}");
        }
        
        // Kiểm tra xem path có phải là WebSocket route không
        public bool IsWebSocketRoute(string path)
        {
            return _webSocketRoutes.ContainsKey(path);
        }
        
        // Lấy WebSocket handler cho một path
        public WebSocketHandlerDelegate? GetWebSocketHandler(string path)
        {
            if (_webSocketRoutes.TryGetValue(path, out var handler))
            {
                return handler;
            }
            
            return null;
        }
        
        public async Task RouteAsync(HttpRequest request, HttpResponse response)
        {
            string originalPath = request.Path;
            if (_routes.TryGetValue(request.Method, out var methodRoutes))
            {
                string path = request.Path;
                
                // Kiểm tra các route tĩnh trước
                if (methodRoutes.TryGetValue(path, out var handler))
                {
                    await handler(request, response);
                    return;
                }
                
                // Kiểm tra các route động (có tham số)
                foreach (var route in methodRoutes)
                {
                    if (IsPathMatch(route.Key, path, out var parameters))
                    {
                        // Thêm tham số vào query params
                        foreach (var param in parameters)
                        {
                            request.QueryParams[param.Key] = param.Value;
                        }
                        
                        await route.Value(request, response);
                        return;
                    }
                }
            }
            
            // Nếu không tìm thấy route
            // Thử phục vụ file tĩnh (hình ảnh) dưới thư mục img
            if (request.Method == "GET" && originalPath.StartsWith("/img/", StringComparison.OrdinalIgnoreCase))
            {
                // URL-decode to support spaces and unicode in filenames
                string rawFileName = originalPath.Substring(5);
                string fileName = Uri.UnescapeDataString(rawFileName);
                string imgRoot = Path.Combine(Directory.GetCurrentDirectory(), "img");
                string fullPath = Path.Combine(imgRoot, fileName);
                // Normalize and ensure the requested file is under img directory (prevent path traversal)
                try
                {
                    string normalizedRoot = Path.GetFullPath(imgRoot);
                    string normalizedPath = Path.GetFullPath(fullPath);
                    if (!normalizedPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new UnauthorizedAccessException("Path traversal");
                    }
                }
                catch
                {
                    // Fall through to 404 below
                    fullPath = string.Empty;
                }

                if (!string.IsNullOrEmpty(fullPath) && File.Exists(fullPath))
                {
                    string ext = Path.GetExtension(fullPath).ToLower();
                    string contentType = ext switch {
                        ".png" => "image/png",
                        ".jpg" => "image/jpeg",
                        ".jpeg" => "image/jpeg",
                        ".gif" => "image/gif",
                        ".webp" => "image/webp",
                        _ => "application/octet-stream"
                    };
                    byte[] bytes = File.ReadAllBytes(fullPath);
                    response.SetBinaryContent(bytes, contentType);
                    return;
                }
            }

            // Thử phục vụ file tĩnh từ thư mục chatimg (bao gồm chatimg/processed/*)
            if (request.Method == "GET" && originalPath.StartsWith("/chatimg/", StringComparison.OrdinalIgnoreCase))
            {
                string rawFileName = originalPath.Substring("/chatimg/".Length);
                string fileName = Uri.UnescapeDataString(rawFileName);
                string imgRoot = Path.Combine(Directory.GetCurrentDirectory(), "chatimg");
                string fullPath = Path.Combine(imgRoot, fileName);
                try
                {
                    string normalizedRoot = Path.GetFullPath(imgRoot);
                    string normalizedPath = Path.GetFullPath(fullPath);
                    if (!normalizedPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new UnauthorizedAccessException("Path traversal");
                    }
                }
                catch
                {
                    fullPath = string.Empty;
                }

                if (!string.IsNullOrEmpty(fullPath) && File.Exists(fullPath))
                {
                    string ext = Path.GetExtension(fullPath).ToLower();
                    string contentType = ext switch {
                        ".png" => "image/png",
                        ".jpg" => "image/jpeg",
                        ".jpeg" => "image/jpeg",
                        ".gif" => "image/gif",
                        ".webp" => "image/webp",
                        _ => "application/octet-stream"
                    };
                    byte[] bytes = File.ReadAllBytes(fullPath);
                    response.SetBinaryContent(bytes, contentType);
                    return;
                }
            }

            response.StatusCode = 404;
            response.StatusDescription = "Not Found";
            response.SetContent("<h1>404 - Page Not Found</h1>", "text/html");
        }
        
        // Kiểm tra xem path có khớp với route không, hỗ trợ các tham số động như :id
        private bool IsPathMatch(string routePath, string requestPath, out Dictionary<string, string> parameters)
        {
            parameters = new Dictionary<string, string>();
            
            string[] routeParts = routePath.Split('/');
            string[] requestParts = requestPath.Split('/');
            
            if (routeParts.Length != requestParts.Length)
                return false;
                
            for (int i = 0; i < routeParts.Length; i++)
            {
                if (routeParts[i].StartsWith(":"))
                {
                    // Đây là một tham số động
                    string paramName = routeParts[i].Substring(1);
                    parameters[paramName] = requestParts[i];
                }
                else if (routeParts[i] != requestParts[i])
                {
                    return false;
                }
            }
            
            return true;
        }
    }
}