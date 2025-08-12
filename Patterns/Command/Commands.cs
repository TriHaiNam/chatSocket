using SocketWebServer;

namespace Patterns.Command
{
    public interface ICommand
    {
        Task ExecuteAsync();
    }

    public class RegisterUserCommand : ICommand
    {
        private readonly JsonStorage _storage;
        private readonly string _username;
        private readonly string _password;
        public RegisterUserCommand(JsonStorage storage, string username, string password)
        { _storage = storage; _username = username; _password = password; }
        public async Task ExecuteAsync() => await _storage.RegisterUserAsync(_username, _password);
    }

    public class ListUsersCommand : ICommand
    {
        private readonly JsonStorage _storage;
        public ListUsersCommand(JsonStorage storage) { _storage = storage; }
        public async Task ExecuteAsync()
        {
            var users = await _storage.GetUsersAsync();
            foreach (var u in users) Console.WriteLine($"User: {u.Username}");
        }
    }

    // Invoker
    public class CommandInvoker
    {
        private readonly Queue<ICommand> _queue = new();
        public void Enqueue(ICommand cmd) => _queue.Enqueue(cmd);
        public async Task ProcessAsync()
        {
            while (_queue.Count > 0)
            {
                var c = _queue.Dequeue();
                await c.ExecuteAsync();
            }
        }
    }
}
