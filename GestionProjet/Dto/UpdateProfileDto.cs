namespace GestionProjet.Dto
{
    public class UpdateProfileDto
    {
        // ✅ INFORMATIONS DE PROFIL (modifiables par l'utilisateur)
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? ProfilePicture { get; set; }  // URL ou base64
        public string? Department { get; set; }
        public string? JobTitle { get; set; }
        public string? Bio { get; set; }

        // ✅ PRÉFÉRENCES (modifiables par l'utilisateur)
        public string? PreferredLanguage { get; set; }  // fr, en, ar
        public string? Theme { get; set; }  // light, dark
        public bool? EmailNotifications { get; set; }
        public bool? PushNotifications { get; set; }
    }
}
