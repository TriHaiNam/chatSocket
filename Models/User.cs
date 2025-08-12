using System;

namespace SocketWebServer
{
    public class User
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    public string Avatar { get; set; } = string.Empty; // filename in /img
        
        public User() { }
        
        public User(string username, string password, string avatar = "")
        {
            Username = username;
            Password = password;
            Avatar = avatar;
        }
    }
}