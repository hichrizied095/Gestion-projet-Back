namespace GestionProjet.Dto
{
    public class TaskAttachmentDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public long? Size { get; set; }
    }
}
