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
    private readonly string _imgDirectory;
    private readonly string _chatImgDirectory;
    // State pattern integration (simplified)
    private Patterns.State.IStorageState _state = new Patterns.State.LoadingState();
    // Bridge backend
    private Patterns.Bridge.IStorageBackend? _backend;
        
        private JsonStorage()
        {
            _dataDirectory = Path.Combine(Directory.GetCurrentDirectory(), "data");
            _imgDirectory = Path.Combine(Directory.GetCurrentDirectory(), "img");
            _chatImgDirectory = Path.Combine(Directory.GetCurrentDirectory(), "chatimg");
            
            // Tạo thư mục data nếu chưa tồn tại
            if (!Directory.Exists(_dataDirectory))
            {
                Directory.CreateDirectory(_dataDirectory);
            }
            if (!Directory.Exists(_imgDirectory))
            {
                Directory.CreateDirectory(_imgDirectory);
            }
            if (!Directory.Exists(_chatImgDirectory))
            {
                Directory.CreateDirectory(_chatImgDirectory);
            }
            
            // Tạo file users.json mặc định nếu chưa tồn tại
            string usersFilePath = Path.Combine(_dataDirectory, "users.json");
            if (!File.Exists(usersFilePath))
            {
                var defaultUsers = new List<User>
                {
                    new User("nntu", "56789", GetRandomAvatar()),
                    new User("AdTekDev", "56789", GetRandomAvatar())
                };
                
                File.WriteAllText(usersFilePath, JsonSerializer.Serialize(defaultUsers));
            }
            
            // Tạo file chatrooms.json mặc định nếu chưa tồn tại
            string chatroomsFilePath = Path.Combine(_dataDirectory, "chatrooms.json");
            if (!File.Exists(chatroomsFilePath))
            {
                // Áp dụng Builder pattern cho việc khởi tạo phòng chat mẫu (demonstration)
                var defaultChatRooms = new List<ChatRoom>
                {
                    new Patterns.Builders.ChatRoomBuilder().WithId("1").Named("General").Build(),
                    new Patterns.Builders.ChatRoomBuilder().WithId("2").Named("Technology").Build(),
                    new Patterns.Builders.ChatRoomBuilder().WithId("3").Named("Random").Build(),
                    new Patterns.Builders.ChatRoomBuilder().WithId("4").Named("Music").Build(),
                    new Patterns.Builders.ChatRoomBuilder().WithId("5").Named("Movies").Build(),
                    new Patterns.Builders.ChatRoomBuilder().WithId("6").Named("Sports").Build(),
                    new Patterns.Builders.ChatRoomBuilder().WithId("7").Named("Gaming").Build(),
                    new Patterns.Builders.ChatRoomBuilder().WithId("8").Named("Study").Build()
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

            // Khởi tạo Bridge backend sau khi thư mục đã sẵn sàng
            _backend = new Patterns.Bridge.JsonFileBackend(_dataDirectory);

            // chuyển sang trạng thái Ready
            _state = new Patterns.State.ReadyState();
            _state.Handle();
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
            if (_backend == null)
            {
                string filePath = Path.Combine(_dataDirectory, "users.json");
                string json = await File.ReadAllTextAsync(filePath);
                return JsonSerializer.Deserialize<List<User>>(json) ?? new List<User>();
            }
            var users = await _backend.LoadAsync<List<User>>("users.json") ?? new List<User>();
            // Iterator pattern usage (demonstration): iterate through users
            var collection = new Patterns.Iterator.UserCollection(users);
            var it = collection.CreateIterator();
            while (it.HasNext()) { var _ = it.Next(); /* no-op to demonstrate traversal */ }
            return users;
        }
        
        public async Task<List<ChatRoom>> GetChatRoomsAsync()
        {
            List<ChatRoom> rooms;
            if (_backend == null)
            {
                string filePath = Path.Combine(_dataDirectory, "chatrooms.json");
                string json = await File.ReadAllTextAsync(filePath);
                rooms = JsonSerializer.Deserialize<List<ChatRoom>>(json) ?? new List<ChatRoom>();
            }
            else
            {
                rooms = await _backend.LoadAsync<List<ChatRoom>>("chatrooms.json") ?? new List<ChatRoom>();
            }
            // Composite pattern usage (demonstration): group and display
            var group = new Patterns.Composite.ChatGroup("All Rooms");
            foreach (var r in rooms) group.Add(new Patterns.Composite.ChatRoomLeaf(r));
            group.Display();
            return rooms;
        }
        
        public async Task<Student> GetStudentAsync()
        {
            string filePath = Path.Combine(_dataDirectory, "student.json");
            string json = await File.ReadAllTextAsync(filePath);
            return JsonSerializer.Deserialize<Student>(json) ?? new Student();
        }
        
        public async Task SaveChatRoomsAsync(List<ChatRoom> chatRooms)
        {
            if (_backend == null)
            {
                string filePath = Path.Combine(_dataDirectory, "chatrooms.json");
                string json = JsonSerializer.Serialize(chatRooms);
                await File.WriteAllTextAsync(filePath, json);
            }
            else
            {
                await _backend.SaveAsync("chatrooms.json", chatRooms);
            }
        }
        
    public async Task<User?> AuthenticateAsync(string username, string password)
        {
            var users = await GetUsersAsync();
            return users.Find(u => u.Username == username && u.Password == password);
        }

    public async Task<bool> SetUserAvatarAsync(string username, string avatarFileName)
        {
            try
            {
        // Validate the file exists in img directory (as selection source)
        string dest = Path.Combine(_imgDirectory, avatarFileName);
        if (!File.Exists(dest)) return false;

                var users = await GetUsersAsync();
                var user = users.FirstOrDefault(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
                if (user == null) return false;
        user.Avatar = avatarFileName;
                if (_backend == null)
                {
                    string usersFilePath = Path.Combine(_dataDirectory, "users.json");
                    await File.WriteAllTextAsync(usersFilePath, JsonSerializer.Serialize(users));
                }
                else
                {
                    // Use Bridge Abstraction
                    var userStorage = new Patterns.Bridge.UserStorage(_backend);
                    await userStorage.SaveUsersAsync(users.Cast<object>());
                }
                return true;
            }
            catch { return false; }
        }

    // List available images from img directory for selection
    public IEnumerable<string> ListImgFiles()
        {
            try
            {
        if (!Directory.Exists(_imgDirectory)) yield break;
        foreach (var f in Directory.GetFiles(_imgDirectory))
                {
                    var ext = Path.GetExtension(f).ToLower();
                    if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".gif")
                    {
                        yield return Path.GetFileName(f);
                    }
                }
            }
            finally { }
        }

        // List background images from chatimg directory for selection
        public IEnumerable<string> ListChatBgFiles()
        {
            try
            {
                if (!Directory.Exists(_chatImgDirectory)) yield break;
                foreach (var f in Directory.GetFiles(_chatImgDirectory))
                {
                    var ext = Path.GetExtension(f).ToLower();
                    if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".gif")
                    {
                        yield return Path.GetFileName(f);
                    }
                }
            }
            finally { }
        }

        // Process a selected background from chatimg and save a cropped/resized copy under chatimg/processed
        public string ProcessBackground(string fileName, int width = 1600, int height = 900)
        {
            try
            {
                var src = Path.Combine(_chatImgDirectory, fileName);
                if (!File.Exists(src)) return string.Empty;
                var processedDir = Path.Combine(_chatImgDirectory, "processed");
                if (!Directory.Exists(processedDir)) Directory.CreateDirectory(processedDir);
                var safeName = Path.GetFileNameWithoutExtension(fileName);
                var destName = safeName + $"-{width}x{height}.jpg";
                var destPath = Path.Combine(processedDir, destName);
                if (!File.Exists(destPath))
                {
                    // Create cropped/resized JPEG
                    var ok = ImageProcessor.ProcessTo16x9(src, destPath, width, height);
                    if (!ok) return string.Empty;
                }
                // return relative path under chatimg for use in cookie and CSS URL
                return Path.Combine("processed", destName).Replace('\\', '/');
            }
            catch { return string.Empty; }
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
            // Factory method usage
            users.Add(Patterns.Factories.UserFactory.CreateBasic(username, password, GetRandomAvatar()));
            
            if (_backend == null)
            {
                string filePath = Path.Combine(_dataDirectory, "users.json");
                string json = JsonSerializer.Serialize(users);
                await File.WriteAllTextAsync(filePath, json);
            }
            else
            {
                var userStorage = new Patterns.Bridge.UserStorage(_backend);
                await userStorage.SaveUsersAsync(users.Cast<object>());
            }
            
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

        // Lấy ngẫu nhiên avatar từ thư mục img
        private string GetRandomAvatar()
        {
            try
            {
                if (!Directory.Exists(_imgDirectory)) return string.Empty;
                var files = Directory.GetFiles(_imgDirectory)
                    .Where(f => {
                        string ext = Path.GetExtension(f).ToLower();
                        return ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".gif"; })
                    .ToArray();
                if (files.Length == 0) return string.Empty;
                var rnd = new Random();
                var file = files[rnd.Next(files.Length)];
                return Path.GetFileName(file); // chỉ lưu tên file
            }
            catch { return string.Empty; }
        }

        // Public helper for other components to fetch a random avatar filename
        public string GetRandomAvatarFilename()
        {
            return GetRandomAvatar();
        }
    }
}