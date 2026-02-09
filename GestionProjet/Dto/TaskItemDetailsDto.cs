namespace GestionProjet.Dto
{
    public class TaskItemDetailsDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string? Description { get; set; }
        public int Percentage { get; set; } = 0;
        public int ColumnId { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime DueDate { get; set; }
        public string? FilePath { get; set; }
        public int? AssignedUserId { get; set; }
        public string? AssignedUsername { get; set; }
        public string? DelayReason { get; set; }

        public List<CommentDto> Comments { get; set; } = new();
        public List<TaskAttachmentDto> Attachments { get; set; } = new();
    }
}
