using System;
using System.ComponentModel.DataAnnotations;

namespace UniversityManagementSystem.Models
{
    public class Submission
    {
        public int Id { get; set; }

        [Required]
        public int AssignmentId { get; set; }
        public Assignment Assignment { get; set; }

        [Required]
        public int StudentId { get; set; }
        public StudentProfile Student { get; set; }

        [DataType(DataType.MultilineText)]
        public string Content { get; set; } // could also be file upload later

        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    }
}
