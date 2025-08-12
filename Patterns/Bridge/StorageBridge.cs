using System.Text.Json;

namespace Patterns.Bridge
{
    // Implementor
    public interface IStorageBackend
    {
        Task SaveAsync<T>(string name, T data);
        Task<T?> LoadAsync<T>(string name);
    }

    // Concrete Implementor (JSON file system)
    public class JsonFileBackend : IStorageBackend
    {
        private readonly string _dir;
        public JsonFileBackend(string dir)
        {
            _dir = dir;
            if (!Directory.Exists(_dir)) Directory.CreateDirectory(_dir);
        }
        public async Task SaveAsync<T>(string name, T data)
        {
            string path = Path.Combine(_dir, name);
            var json = JsonSerializer.Serialize(data);
            await File.WriteAllTextAsync(path, json);
        }
        public async Task<T?> LoadAsync<T>(string name)
        {
            string path = Path.Combine(_dir, name);
            if (!File.Exists(path)) return default;
            var json = await File.ReadAllTextAsync(path);
            return JsonSerializer.Deserialize<T>(json);
        }
    }

    // Abstraction
    public abstract class StorageAbstraction
    {
        protected readonly IStorageBackend Backend;
        protected StorageAbstraction(IStorageBackend backend) { Backend = backend; }
        public abstract Task SaveUsersAsync(IEnumerable<object> users);
    }

    // Refined Abstraction
    public class UserStorage : StorageAbstraction
    {
        public UserStorage(IStorageBackend backend) : base(backend) {}
        public override Task SaveUsersAsync(IEnumerable<object> users) => Backend.SaveAsync("users.json", users);
    }
}
