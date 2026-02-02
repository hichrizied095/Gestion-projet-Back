namespace GestionProjet.Dto
{
    public class MeetingDto
    {
        public int Id { get; set; }
        public DateTime MeetingDate { get; set; }
        public TimeSpan StartTime { get; set; }           // ← NOUVEAU
        public TimeSpan EndTime { get; set; }             // ← NOUVEAU
        public int DurationMinutes { get; set; }          // ← NOUVEAU
        public int ProjectId { get; set; }
        public string ProjectTitle { get; set; }

        public int ProjectOwnerId { get; set; }

        public List<string> Attendees { get; set; } = new();
        public List<int> AttendeesIds { get; set; } = new(); // ← Ajoutez cette ligne
        public List<string> Decisions { get; set; } = new();
        public List<int> TaskAssignedUserIds { get; set; } = new(); // ← Ajoutez cette ligne
        // Propriété calculée pour affichage
        public string TimeRange => $"{StartTime:hh\\:mm} - {EndTime:hh\\:mm}";
    }
}