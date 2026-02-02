namespace GestionProjet.Entities
{
    public class Attachment
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public int TaskItemId { get; set; }
        public TaskItem TaskItem { get; set; }
    }
}
