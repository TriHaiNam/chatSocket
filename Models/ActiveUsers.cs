using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Net;

namespace SocketWebServer
{
    // Thông tin về người dùng đang hoạt động
    public class ActiveUser
    {
        public string Id { get; set; }          // ID định danh duy nhất cho user
        public string IpAddress { get; set; }   // Địa chỉ IP
        public string UserAgent { get; set; }   // Thông tin trình duyệt
        public DateTime LastActivity { get; set; } // Thời điểm hoạt động gần nhất
        public string Username { get; set; }    // Username nếu đã đăng nhập
    public string Avatar { get; set; } = string.Empty; // avatar file
        
        public ActiveUser(string id, string ipAddress, string userAgent)
        {
            Id = id;
            IpAddress = ipAddress;
            UserAgent = userAgent;
            LastActivity = DateTime.Now;
            Username = "Guest";
        }
    }
    
    // Singleton để quản lý danh sách người dùng đang trực tuyến
    public class ActiveUsers
    {
        private static ActiveUsers? _instance;
        private static readonly object _lock = new object();
        
        private ConcurrentDictionary<string, ActiveUser> _users; // Thread-safe dictionary
        
        private ActiveUsers()
        {
            _users = new ConcurrentDictionary<string, ActiveUser>();
        }
        
        public static ActiveUsers Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        _instance ??= new ActiveUsers();
                    }
                }
                return _instance;
            }
        }
        
        // Thêm hoặc cập nhật người dùng
        public void AddOrUpdate(string id, string ipAddress, string userAgent)
        {
            _users.AddOrUpdate(
                id,
                new ActiveUser(id, ipAddress, userAgent),
                (key, existingUser) => {
                    existingUser.LastActivity = DateTime.Now;
                    return existingUser;
                }
            );
        }
        
        // Cập nhật tên người dùng khi đăng nhập
        public void UpdateUsername(string id, string username)
        {
            if (_users.TryGetValue(id, out var user))
            {
                user.Username = username;
            }
        }

        public void UpdateAvatar(string id, string avatar)
        {
            if (_users.TryGetValue(id, out var user))
            {
                user.Avatar = avatar;
            }
        }
        
        // Lấy tất cả người dùng đang hoạt động (hoạt động trong 5 phút gần đây)
        public List<ActiveUser> GetActiveUsers()
        {
            var now = DateTime.Now;
            var activeUsers = new List<ActiveUser>();
            
            foreach (var user in _users.Values)
            {
                if ((now - user.LastActivity).TotalMinutes <= 5)
                {
                    activeUsers.Add(user);
                }
            }
            
            return activeUsers;
        }
        
        // Xóa người dùng không hoạt động (không hoạt động trong 10 phút)
public void CleanupInactiveUsers()
{
    var now = DateTime.Now;
    
    foreach (var user in _users)
    {
        if ((now - user.Value.LastActivity).TotalMinutes > 10)
        {
            _users.TryRemove(user.Key, out _);
        }
    }
}
    }
}