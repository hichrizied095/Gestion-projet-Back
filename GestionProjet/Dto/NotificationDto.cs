namespace GestionProjet.Dto
{
    public class NotificationDto
    {
        public string Title { get; set; } = string.Empty;
        public string Project { get; set; } = string.Empty;
        public int ProjectId { get; set; }
        public int TaskId { get; set; }
        public DateTime Date { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
