namespace TaskManagementAPI.Models
{
    public class Project
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public ICollection<Task> Tasks { get; set; } = new List<Task>();
        public string UserId { get; set; }
    }
}
