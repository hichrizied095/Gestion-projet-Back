namespace GestionProjet.Entities
{
    public class Notification
    {
        public int Id { get; set; }

        // 🔹 Utilisateur concerné
        public int UserId { get; set; }
        public User User { get; set; }   // Relation

        // 🔹 Lien vers la tâche (optionnel)
        public int? TaskItemId { get; set; }
        public TaskItem? TaskItem { get; set; }

        // 🔹 Lien vers le projet (optionnel)
        public int? ProjectId { get; set; }
        public Project? Project { get; set; }
        public int? MeetingId { get; set; }
        public Meeting? Meeting { get; set; }

        // 🔹 Infos de la notification
        public string Message { get; set; }
        public string? Link { get; set; }
        public bool IsRead { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

