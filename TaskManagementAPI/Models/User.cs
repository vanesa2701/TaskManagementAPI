using Microsoft.AspNetCore.Identity;

namespace TaskManagementAPI.Models
{
    public class User : IdentityUser
    {
        public ICollection<Project> Projects { get; set; }
    }
}