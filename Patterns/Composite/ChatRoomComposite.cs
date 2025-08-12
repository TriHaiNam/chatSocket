using SocketWebServer;

namespace Patterns.Composite
{
    // Component interface
    public interface IChatComponent
    {
        string Name { get; }
        void Display();
    }

    // Leaf
    public class ChatRoomLeaf : IChatComponent
    {
        private readonly ChatRoom _room;
        public ChatRoomLeaf(ChatRoom room) { _room = room; }
        public string Name => _room.Name;
        public void Display() => Console.WriteLine($"Room: {Name} (messages: {_room.Messages.Count})");
    }

    // Composite
    public class ChatGroup : IChatComponent
    {
        private readonly List<IChatComponent> _children = new();
        public string Name { get; }
        public ChatGroup(string name) { Name = name; }
        public void Add(IChatComponent c) => _children.Add(c);
        public void Remove(IChatComponent c) => _children.Remove(c);
        public void Display()
        {
            Console.WriteLine($"Group: {Name}");
            foreach (var c in _children) c.Display();
        }
    }
}
