using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SocketWebServer
{
    // Đại diện cho một handler xử lý một route cụ thể
    public delegate Task RouteHandlerDelegate(HttpRequest request, HttpResponse response);

    // Lớp WebRouter định tuyến các request đến handler tương ứng
    public class WebRouter
    {
        private Dictionary<string, Dictionary<string, RouteHandlerDelegate>> _routes;
        
        public WebRouter()
        {
            _routes = new Dictionary<string, Dictionary<string, RouteHandlerDelegate>>(StringComparer.OrdinalIgnoreCase);
            _routes["GET"] = new Dictionary<string, RouteHandlerDelegate>(StringComparer.OrdinalIgnoreCase);
            _routes["POST"] = new Dictionary<string, RouteHandlerDelegate>(StringComparer.OrdinalIgnoreCase);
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
        
        public async Task RouteAsync(HttpRequest request, HttpResponse response)
        {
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