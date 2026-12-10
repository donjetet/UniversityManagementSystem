using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace UniversityManagementSystem.Models
{
    public class ProfessorProfile
    {
        public int Id { get; set; }

        [Required]
        public string FullName { get; set; }

        public string UserId { get; set; } // lidhja me IdentityUser

        public ICollection<Course> Courses { get; set; }
    }
}
