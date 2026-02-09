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

        // ✅ NOUVEAUX ATTRIBUTS - INFORMATIONS DE PROFIL
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? ProfilePicture { get; set; }  // URL ou chemin vers l'image
        public string? Department { get; set; }  // Département (IT, RH, Finance, etc.)
        public string? JobTitle { get; set; }  // Poste (Développeur, Manager, etc.)
        public string? Bio { get; set; }  // Biographie courte

        // ✅ NOUVEAUX ATTRIBUTS - ACTIVITÉ ET STATISTIQUES
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastLoginDate { get; set; }
        public int TotalTasksCompleted { get; set; } = 0;
        public int TotalProjectsCreated { get; set; } = 0;

        // ✅ NOUVEAUX ATTRIBUTS - PRÉFÉRENCES
        public string PreferredLanguage { get; set; } = "fr";  // fr, en, ar
        public string Theme { get; set; } = "light";  // light, dark
        public bool EmailNotifications { get; set; } = true;
        public bool PushNotifications { get; set; } = true;

        // ✅ NOUVEAUX ATTRIBUTS - GESTION ET SÉCURITÉ
        public bool IsActive { get; set; } = true;  // Compte actif/désactivé
        public DateTime? UpdatedAt { get; set; }

        // Relations existantes
        public ICollection<Project> Projects { get; set; }
        public ICollection<Notification> Notifications { get; set; }
        public ICollection<TaskItem> AssignedTasks { get; set; }
    }
}