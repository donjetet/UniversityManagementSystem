using System;
using System.ComponentModel.DataAnnotations;

namespace UniversityManagementSystem.Models
{
    public class Assignment
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Title { get; set; }

        [DataType(DataType.MultilineText)]
        public string Description { get; set; }

        [DataType(DataType.Date)]
        public DateTime DueDate { get; set; }

        // Marrëdhënia me Course
        public int CourseId { get; set; }
        public Course? Course { get; set; }

        public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
    }
}
