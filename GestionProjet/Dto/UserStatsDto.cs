namespace GestionProjet.Dto
{
    public class UserStatsDto
    {
        public int UserId { get; set; }
        public string Username { get; set; }
        public int TotalTasksCompleted { get; set; }
        public int TotalProjectsCreated { get; set; }
        public DateTime? LastLoginDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public int DaysSinceCreation { get; set; }  // Calculé
        public double TasksPerDay { get; set; }  // Calculé
    }
}
