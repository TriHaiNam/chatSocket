using SocketWebServer;

namespace Patterns.Iterator
{
    public interface IIterator<T>
    {
        bool HasNext();
        T Next();
    }

    public interface IAggregate<T>
    {
        IIterator<T> CreateIterator();
    }

    public class UserCollection : IAggregate<User>
    {
        private readonly List<User> _users;
        public UserCollection(List<User> users) { _users = users; }
        public IIterator<User> CreateIterator() => new UserIterator(_users);
    }

    public class UserIterator : IIterator<User>
    {
        private readonly List<User> _users;
        private int _index = 0;
        public UserIterator(List<User> users) { _users = users; }
        public bool HasNext() => _index < _users.Count;
        public User Next() => _users[_index++];
    }
}
