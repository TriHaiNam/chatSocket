using SocketWebServer;

namespace Patterns.Factories
{
    // Factory Method: tạo User với khả năng mở rộng validation / hashing sau này
    public static class UserFactory
    {
        public static User CreateBasic(string username, string password, string avatar = "")
        {
            return new User(username, password, avatar);
        }
    }
}
