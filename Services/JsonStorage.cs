using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace SocketWebServer
{
    // Áp dụng Singleton Pattern để đảm bảo chỉ có một đối tượng JsonStorage
    public class JsonStorage
    {
        private static JsonStorage? _instance;
        private static readonly object _lock = new object();
        
        private readonly string _dataDirectory;
        
        private JsonStorage()
        {
            _dataDirectory = Path.Combine(Directory.GetCurrentDirectory(), "data");
            
            // Tạo thư mục data nếu chưa tồn tại
            if (!Directory.Exists(_dataDirectory))
            {
                Directory.CreateDirectory(_dataDirectory);
            }
            
            // Tạo file users.json mặc định nếu chưa tồn tại
            string usersFilePath = Path.Combine(_dataDirectory, "users.json");
            if (!File.Exists(usersFilePath))
            {
                var defaultUsers = new List<User>
                {
                    new User("nntu", "56789"),
                    new User("AdTekDev", "56789")
                };
                
                File.WriteAllText(usersFilePath, JsonSerializer.Serialize(defaultUsers));
            }
            
            // Tạo file chatrooms.json mặc định nếu chưa tồn tại
            string chatroomsFilePath = Path.Combine(_dataDirectory, "chatrooms.json");
            if (!File.Exists(chatroomsFilePath))
            {
                var defaultChatRooms = new List<ChatRoom>
                {
                    new ChatRoom("1", "General"),
                    new ChatRoom("2", "Technology"),
                    new ChatRoom("3", "Random")
                };
                
                File.WriteAllText(chatroomsFilePath, JsonSerializer.Serialize(defaultChatRooms));
            }
            
            // Tạo file student.json mặc định nếu chưa tồn tại
            string studentFilePath = Path.Combine(_dataDirectory, "student.json");
            if (!File.Exists(studentFilePath))
            {
                var defaultStudent = new Student("SV001", "Nguyễn Văn A", "PC123");
                
                File.WriteAllText(studentFilePath, JsonSerializer.Serialize(defaultStudent));
            }
        }
        
        public static JsonStorage Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        _instance ??= new JsonStorage();
                    }
                }
                return _instance;
            }
        }
        
        public async Task<List<User>> GetUsersAsync()
        {
            string filePath = Path.Combine(_dataDirectory, "users.json");
            string json = await File.ReadAllTextAsync(filePath);
            return JsonSerializer.Deserialize<List<User>>(json) ?? new List<User>();
        }
        
        public async Task<List<ChatRoom>> GetChatRoomsAsync()
        {
            string filePath = Path.Combine(_dataDirectory, "chatrooms.json");
            string json = await File.ReadAllTextAsync(filePath);
            return JsonSerializer.Deserialize<List<ChatRoom>>(json) ?? new List<ChatRoom>();
        }
        
        public async Task<Student> GetStudentAsync()
        {
            string filePath = Path.Combine(_dataDirectory, "student.json");
            string json = await File.ReadAllTextAsync(filePath);
            return JsonSerializer.Deserialize<Student>(json) ?? new Student();
        }
        
        public async Task SaveChatRoomsAsync(List<ChatRoom> chatRooms)
        {
            string filePath = Path.Combine(_dataDirectory, "chatrooms.json");
            string json = JsonSerializer.Serialize(chatRooms);
            await File.WriteAllTextAsync(filePath, json);
        }
        
        public async Task<User?> AuthenticateAsync(string username, string password)
        {
            var users = await GetUsersAsync();
            return users.Find(u => u.Username == username && u.Password == password);
        }
        
        // Thêm phương thức mới để kiểm tra người dùng đã tồn tại
        public async Task<bool> UserExistsAsync(string username)
        {
            var users = await GetUsersAsync();
            return users.Exists(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        }
        
        // Thêm phương thức mới để đăng ký người dùng
        public async Task<bool> RegisterUserAsync(string username, string password)
        {
            if (await UserExistsAsync(username))
                return false;
                
            var users = await GetUsersAsync();
            users.Add(new User(username, password));
            
            string filePath = Path.Combine(_dataDirectory, "users.json");
            string json = JsonSerializer.Serialize(users);
            await File.WriteAllTextAsync(filePath, json);
            
            return true;
        }
        
        public async Task<ChatRoom?> GetChatRoomByIdAsync(string id)
        {
            var chatRooms = await GetChatRoomsAsync();
            return chatRooms.Find(r => r.Id == id);
        }
        
        public async Task UpdateChatRoomAsync(ChatRoom chatRoom)
        {
            var chatRooms = await GetChatRoomsAsync();
            int index = chatRooms.FindIndex(r => r.Id == chatRoom.Id);
            
            if (index >= 0)
            {
                chatRooms[index] = chatRoom;
                await SaveChatRoomsAsync(chatRooms);
            }
        }
    }
}