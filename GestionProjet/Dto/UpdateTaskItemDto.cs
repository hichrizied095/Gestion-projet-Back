namespace GestionProjet.Dto
{
    public class UpdateTaskItemDto
    {
        public string Title { get; set; }
        public string? Description { get; set; }
        public int Percentage { get; set; } = 0;
        public bool IsCompleted { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime DueDate { get; set; }
        public int? AssignedUserId { get; set; }
        public string? DelayReason { get; set; }
    }
}
