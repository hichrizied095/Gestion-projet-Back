namespace GestionProjet.Dto
{
    public class DecisionDetailDto
    {
        public int TaskId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public DateTime? DueDate { get; set; }
        public bool IsCompleted { get; set; }
        public string AssignedTo { get; set; }
        public int? AssignedUserId { get; set; }
        public int? Percentage { get; set; }  // ✅ Poids de la tâche
        public int ColumnId { get; set; }     // ✅ Statut (1=À faire, 2=En cours, 3=Terminé)
    }
}