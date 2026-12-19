namespace ShoeStore.Models
{
    public class UserSession
    {
        public int? UserId { get; set; }
        public string FullName { get; set; }
        public string Login { get; set; }
        public string RoleName { get; set; }

        public bool IsManager
        {
            get { return RoleName == "Менеджер" || RoleName == "Администратор"; }
        }

        public bool IsAdmin
        {
            get { return RoleName == "Администратор"; }
        }
    }
}
