using System.ComponentModel.DataAnnotations;

namespace TaskManagementAPI.DTOs
{
    public class ProjectDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public List<TaskDto> Tasks { get; set; }
    }

}
