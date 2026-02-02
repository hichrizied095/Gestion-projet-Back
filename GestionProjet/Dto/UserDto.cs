namespace GestionProjet.Dto
{
    public class UserDto
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Role { get; set; }
        public bool IsApproved { get; set; } = false;

    }
}
