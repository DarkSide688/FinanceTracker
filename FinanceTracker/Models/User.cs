namespace FinanceTracker.Models
{
    public class User
    {
        public string Id { get; set; }
        public string UserName { get; set; }
        public string Role { get; set; }
        public string Password { get; set; }
        public bool HasFamilyAccess { get; set; }

        public User() { }

        public User(string id, string userName, string password, bool hasFamilyAccess = false, string role = "User")
        {
            Id = id;
            UserName = userName;
            Password = password;
            Role = role;
            HasFamilyAccess = hasFamilyAccess;
        }
    }
}