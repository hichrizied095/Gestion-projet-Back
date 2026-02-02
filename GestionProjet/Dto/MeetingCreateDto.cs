namespace GestionProjet.Dto
{
    public class MeetingCreateDto
    {
        public DateTime MeetingDate { get; set; }           // Date seulement
        public TimeSpan StartTime { get; set; }             // ← NOUVEAU : Heure de début
        public TimeSpan EndTime { get; set; }               // ← NOUVEAU : Heure de fin
        public int DurationMinutes { get; set; }            // ← NOUVEAU : Durée en minutes        public int ProjectId { get; set; }
        public int ProjectId { get; set; }

        public List<int> AttendeesIds { get; set; } = new();
        public List<int> TaskItemIds { get; set; } = new();
    }
}
