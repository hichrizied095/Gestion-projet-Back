namespace GestionProjet.Dto
{
    public class MeetingDecisionDto
    {
        public int TaskId { get; set; }
        public string TaskTitle { get; set; }
        public string Owner { get; set; }
        public DateTime DueDate { get; set; }
    }
}
