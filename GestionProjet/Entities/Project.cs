namespace GestionProjet.Entities
{
    public class Project
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int OwnerId { get; set; }
        public User Owner { get; set; }

        public ICollection<BoardColumn> Columns { get; set; }
        public ICollection<Notification> Notifications { get; set; }
        public ICollection<TaskItem> Tasks { get; set; }
        public ICollection<Meeting> Meetings { get; set; }


    }
}
