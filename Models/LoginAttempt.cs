using System;

namespace Dav4BokaroDotNet.Models
{
    public class LoginAttempt
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }
}
