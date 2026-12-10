using Microsoft.AspNetCore.Identity;

namespace UniversityManagementSystem.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string Role { get; set; } // Admin, Professor, Student
    }
}
