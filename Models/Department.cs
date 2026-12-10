using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace UniversityManagementSystem.Models
{
    public class Department
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public required string Name { get; set; }

        public ICollection<Course> Courses { get; set; } = new List<Course>();
    }
}