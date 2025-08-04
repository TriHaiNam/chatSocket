using System;

namespace SocketWebServer
{
    public class Student
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty; 
        public string PCNumber { get; set; } = string.Empty;

        public Student() { }

        public Student(string id, string fullName, string pcNumber)
        {
            Id = id;
            FullName = fullName;
            PCNumber = pcNumber;
        }
    }
}