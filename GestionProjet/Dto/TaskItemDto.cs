namespace GestionProjet.Dto
{
    public class TaskItemDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string? Description { get; set; }
        public int Percentage { get; set; } = 0;
        public int ColumnId { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime DueDate { get; set; }
        public int ProjectId { get; set; }
        public string ProjectTitle { get; set; }
        public string? AssignedUsername { get; set; }
        public string? DelayReason { get; set; }

    }
}
