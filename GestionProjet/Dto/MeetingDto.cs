namespace GestionProjet.Dto
{
    public class MeetingDto
    {
        public int Id { get; set; }
        public DateTime MeetingDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int DurationMinutes { get; set; }
        public int ProjectId { get; set; }
        public string ProjectTitle { get; set; }

        public int ProjectOwnerId { get; set; }

        public List<string> Attendees { get; set; } = new();
        public List<int> AttendeesIds { get; set; } = new();

        // ✅ ANCIEN CHAMP (garder pour compatibilité)
        public List<string> Decisions { get; set; } = new();

        // ✅ NOUVEAU CHAMP: Objets complets avec tous les détails
        public List<MeetingDecisionDto> DecisionsDetails { get; set; } = new();

        public List<int> TaskAssignedUserIds { get; set; } = new();

        // Propriété calculée pour affichage
        public string TimeRange => $"{StartTime:hh\\:mm} - {EndTime:hh\\:mm}";
    }
}