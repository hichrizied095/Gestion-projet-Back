namespace GestionProjet.Entities
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public byte[] PasswordHash { get; set; }
        public byte[] PasswordSalt { get; set; }
        public string Role { get; set; } = "Member";
        public bool IsApproved { get; set; } = false;

        public ICollection<Project> Projects { get; set; }
        public ICollection<Notification> Notifications { get; set; }   

    }
}
