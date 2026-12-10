using System;
using System.ComponentModel.DataAnnotations;

namespace UniversityManagementSystem.Models
{
    public class Enrollment
    {
        public int Id { get; set; }

        public int CourseId { get; set; }
        public Course Course { get; set; }

        public int StudentId { get; set; }
        public StudentProfile Student { get; set; }

        public DateTime EnrolledOn { get; set; }
    }
}