namespace GestionProjet.Dto
{
    public class MeetingDecisionDto
    {
        public int TaskId { get; set; }
        public string TaskTitle { get; set; }
        public string Owner { get; set; }
        public DateTime DueDate { get; set; }
        public int Percentage { get; set; }  // Poids de la tâche
        public bool IsCompleted { get; set; }  // Statut terminé/non terminé
        public int ColumnId { get; set; }  // ID de la colonne Kanban
        public string Description { get; set; }  // Description de la tâche
        public int? AssignedUserId { get; set; }
    }
}
