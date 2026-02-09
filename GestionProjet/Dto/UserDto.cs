namespace GestionProjet.Dto
{
    public class UserDto
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Role { get; set; }
        public bool IsApproved { get; set; } = false;

        // ✅ NOUVEAUX CHAMPS - INFORMATIONS DE PROFIL
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? ProfilePicture { get; set; }
        public string? Department { get; set; }
        public string? JobTitle { get; set; }
        public string? Bio { get; set; }

        // ✅ NOUVEAUX CHAMPS - ACTIVITÉ ET STATISTIQUES
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginDate { get; set; }
        public int TotalTasksCompleted { get; set; }
        public int TotalProjectsCreated { get; set; }

        // ✅ NOUVEAUX CHAMPS - PRÉFÉRENCES
        public string PreferredLanguage { get; set; }
        public string Theme { get; set; }
        public bool EmailNotifications { get; set; }
        public bool PushNotifications { get; set; }

        // ✅ NOUVEAUX CHAMPS - GESTION
        public bool IsActive { get; set; }
    }
}