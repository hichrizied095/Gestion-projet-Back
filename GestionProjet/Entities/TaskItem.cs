namespace GestionProjet.Entities
{
    public class TaskItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsCompleted { get; set; }
        public DateTime StartDate { get; set; }    
        public DateTime DueDate { get; set; }
        public string? FilePath { get; set; }
        public int Percentage { get; set; } = 0;  // Entre 0 et 100
        public int? AssignedUserId { get; set; }  // nullable pour ne pas forcer l’assignation
        public User? AssignedUser { get; set; }
        public string? DelayReason { get; set; }

        public int ColumnId { get; set; }
        public BoardColumn Column { get; set; }
        public int? ProjectId { get; set; }
        public Project Project { get; set; }
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
        public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
        public ICollection<Notification> Notifications { get; set; }


    }
}
