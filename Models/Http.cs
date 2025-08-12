using System;
using System.Collections.Generic;
using System.Text;

namespace SocketWebServer
{
    // Lớp xử lý HTTP Request
    public class HttpRequest
    {
        public string Method { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public Dictionary<string, string> Headers { get; set; }
        public string Body { get; set; } = string.Empty;
        public Dictionary<string, string> QueryParams { get; set; }
        public Dictionary<string, string> Cookies { get; set; }
        public Dictionary<string, string> FormData { get; set; }
        
        // Thêm thông tin về client
        public string ClientIpAddress { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty; // Có thể là cookie hoặc ID tạm thời
        public string UserAgent { get; set; } = string.Empty;
        
        // Thêm trường để kiểm tra yêu cầu WebSocket
        public bool IsWebSocketRequest { get; set; } = false;

        public HttpRequest()
        {
            Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            QueryParams = new Dictionary<string, string>();
            Cookies = new Dictionary<string, string>();
            FormData = new Dictionary<string, string>();
        }
    }

    // Lớp xử lý HTTP Response
    public class HttpResponse
    {
        public string Version { get; set; } = "HTTP/1.1";
        public int StatusCode { get; set; } = 200;
        public string StatusDescription { get; set; } = "OK";
        public Dictionary<string, string> Headers { get; set; }
        public string Body { get; set; } = "";
    public bool HasBinaryBody { get; private set; } = false;
    public byte[]? BinaryBody { get; private set; }

        public HttpResponse()
        {
            Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Headers["Server"] = "Socket Web Server";
            Headers["Date"] = DateTime.Now.ToString("r");
            Headers["Connection"] = "close";
        }

        public void SetContent(string content, string contentType = "text/html; charset=utf-8")
        {
            Body = content;
            Headers["Content-Type"] = contentType;
            Headers["Content-Length"] = Encoding.UTF8.GetByteCount(content).ToString();
            HasBinaryBody = false;
            BinaryBody = null;
        }

        public void SetBinaryContent(byte[] data, string contentType)
        {
            BinaryBody = data;
            HasBinaryBody = true;
            Headers["Content-Type"] = contentType;
            Headers["Content-Length"] = data.Length.ToString();
        }

        public void SetCookie(string name, string value, int expiresDays = 1, bool httpOnly = true)
        {
            string cookieValue = $"{name}={value}; Path=/; Max-Age={expiresDays * 86400}";
            if (httpOnly)
                cookieValue += "; HttpOnly";

            if (!Headers.ContainsKey("Set-Cookie"))
                Headers["Set-Cookie"] = cookieValue;
            else
                Headers["Set-Cookie"] += "\r\n" + cookieValue;
        }

        public void Redirect(string location)
        {
            StatusCode = 302;
            StatusDescription = "Found";
            Headers["Location"] = location;
        }

        public override string ToString()
        {
            if (HasBinaryBody)
            {
                // Only return headers section; binary will be written separately
                StringBuilder hs = new StringBuilder();
                hs.AppendLine($"{Version} {StatusCode} {StatusDescription}");
                foreach (var header in Headers)
                {
                    hs.AppendLine($"{header.Key}: {header.Value}");
                }
                hs.AppendLine();
                return hs.ToString();
            }
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"{Version} {StatusCode} {StatusDescription}");

            foreach (var header in Headers)
            {
                sb.AppendLine($"{header.Key}: {header.Value}");
            }

            sb.AppendLine();
            sb.Append(Body);

            return sb.ToString();
        }
    }

    // Lớp phân tích HTTP Request
    public static class HttpParser
    {
        public static HttpRequest Parse(string requestString)
        {
            HttpRequest request = new HttpRequest();

            string[] lines = requestString.Split(new[] { "\r\n" }, StringSplitOptions.None);

            if (lines.Length == 0)
                return request;

            // Phân tích dòng đầu tiên (request line)
            string[] requestLine = lines[0].Split(' ');
            if (requestLine.Length >= 3)
            {
                request.Method = requestLine[0].ToUpper();
                request.Version = requestLine[2];

                // Phân tích path và query parameters
                string fullPath = requestLine[1];
                int queryIndex = fullPath.IndexOf('?');

                if (queryIndex >= 0)
                {
                    // Decode URL-encoded path (handles spaces, parentheses, unicode, etc.)
                    request.Path = Uri.UnescapeDataString(fullPath.Substring(0, queryIndex));
                    string queryString = fullPath.Substring(queryIndex + 1);
                    ParseQueryString(queryString, request.QueryParams);
                }
                else
                {
                    // Decode URL-encoded path when no query string
                    request.Path = Uri.UnescapeDataString(fullPath);
                }
            }

            // Phân tích headers
            int i = 1;
            while (i < lines.Length && !string.IsNullOrEmpty(lines[i]))
            {
                int colonIndex = lines[i].IndexOf(':');
                if (colonIndex > 0)
                {
                    string key = lines[i].Substring(0, colonIndex).Trim();
                    string value = lines[i].Substring(colonIndex + 1).Trim();
                    request.Headers[key] = value;

                    // Phân tích cookies nếu có
                    if (key.Equals("Cookie", StringComparison.OrdinalIgnoreCase))
                    {
                        ParseCookies(value, request.Cookies);
                    }
                    
                    if (key.Equals("User-Agent", StringComparison.OrdinalIgnoreCase))
                    {
                        request.UserAgent = value;
                    }
                    
                    // Kiểm tra yêu cầu WebSocket
                    if (key.Equals("Upgrade", StringComparison.OrdinalIgnoreCase) && 
                        value.Equals("websocket", StringComparison.OrdinalIgnoreCase))
                    {
                        request.IsWebSocketRequest = true;
                    }
                }
                i++;
            }

            // Phân tích body
            if (i < lines.Length)
            {
                request.Body = string.Join("\r\n", lines, i + 1, lines.Length - i - 1);

                // Xử lý form data nếu là POST request
                if (request.Method == "POST" && request.Headers.ContainsKey("Content-Type"))
                {
                    string contentType = request.Headers["Content-Type"];
                    if (contentType.StartsWith("application/x-www-form-urlencoded"))
                    {
                        ParseFormEncoded(request.Body, request.FormData);
                    }
                }
            }

            return request;
        }

        private static void ParseQueryString(string query, Dictionary<string, string> output)
        {
            if (string.IsNullOrEmpty(query))
                return;

            foreach (string pair in query.Split('&'))
            {
                int equalsIndex = pair.IndexOf('=');
                if (equalsIndex >= 0)
                {
                    string key = Uri.UnescapeDataString(pair.Substring(0, equalsIndex));
                    string value = Uri.UnescapeDataString(pair.Substring(equalsIndex + 1));
                    output[key] = value;
                }
                else
                {
                    output[Uri.UnescapeDataString(pair)] = string.Empty;
                }
            }
        }

        // Parse application/x-www-form-urlencoded where '+' represents space
        private static void ParseFormEncoded(string body, Dictionary<string, string> output)
        {
            if (string.IsNullOrEmpty(body))
                return;

            foreach (string pair in body.Split('&'))
            {
                int equalsIndex = pair.IndexOf('=');
                if (equalsIndex >= 0)
                {
                    string rawKey = pair.Substring(0, equalsIndex);
                    string rawVal = pair.Substring(equalsIndex + 1);
                    // Replace '+' with ' ' before percent-decoding per x-www-form-urlencoded spec
                    string key = Uri.UnescapeDataString(rawKey.Replace('+', ' '));
                    string value = Uri.UnescapeDataString(rawVal.Replace('+', ' '));
                    output[key] = value;
                }
                else
                {
                    output[Uri.UnescapeDataString(pair.Replace('+', ' '))] = string.Empty;
                }
            }
        }

        private static void ParseCookies(string cookieHeader, Dictionary<string, string> output)
        {
            string[] cookies = cookieHeader.Split(';');
            foreach (string cookie in cookies)
            {
                int equalsIndex = cookie.IndexOf('=');
                if (equalsIndex >= 0)
                {
                    string key = cookie.Substring(0, equalsIndex).Trim();
                    string value = cookie.Substring(equalsIndex + 1).Trim();
                    output[key] = value;
                }
            }
        }
    }
}