namespace GestionProjet.Entities
{
    public class MeetingDecision
    {
        public int Id { get; set; }

        public int MeetingId { get; set; }
        public Meeting Meeting { get; set; }

        public int TaskItemId { get; set; }
        public TaskItem TaskItem { get; set; }
    }
}
