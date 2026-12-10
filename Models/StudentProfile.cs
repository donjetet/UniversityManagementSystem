using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace UniversityManagementSystem.Models
{
    public class StudentProfile
    {
        public int Id { get; set; }

        [Required]
        public required string FullName { get; set; }

        public required string UserId { get; set; } // lidhja me IdentityUser

        public ICollection<Enrollment> Enrollments { get; set; }

        public ApplicationUser User { get; set; }
    }
}