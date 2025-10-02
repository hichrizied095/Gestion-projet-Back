namespace GestionProjet.Entities
{
    public class BoardColumn
    {
        public int Id { get; set; }
        public string Name { get; set; }

        public int ProjectId { get; set; }
        public Project Project { get; set; }

        public ICollection<TaskItem> Tasks { get; set; }
    }
}
