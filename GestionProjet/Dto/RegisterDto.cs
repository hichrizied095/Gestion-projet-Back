namespace GestionProjet.Dto
{
    public class RegisterDto
    {
        // ✅ CHAMPS OBLIGATOIRES
        public string Username { get; set; }
        public string Password { get; set; }
        public string Role { get; set; }

        // ✅ NOUVEAUX CHAMPS OPTIONNELS (inscription)
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Department { get; set; }
        public string? JobTitle { get; set; }
        public string? ProfilePicture { get; set; }

    }
}