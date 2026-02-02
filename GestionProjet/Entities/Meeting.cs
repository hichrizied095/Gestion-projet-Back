namespace GestionProjet.Entities
{
    public class Meeting
    {
        public int Id { get; set; }

        public DateTime MeetingDate { get; set; }         // Date de la réunion
        public TimeSpan StartTime { get; set; }           // ← NOUVEAU : Heure de début
        public TimeSpan EndTime { get; set; }             // ← NOUVEAU : Heure de fin
        public int DurationMinutes { get; set; }          // ← NOUVEAU : Durée en minutes        // Relation obligatoire avec un projet
        public int ProjectId { get; set; }
        public Project Project { get; set; }

        // Liens
        public ICollection<MeetingAttendee> Attendees { get; set; } = new List<MeetingAttendee>();
        public ICollection<MeetingDecision> Decisions { get; set; } = new List<MeetingDecision>();
        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    }
}
