using System;
using System.ComponentModel.DataAnnotations;

namespace UniversityManagementSystem.Models
{
    public class ProfessorCourseViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int EnrollmentCount { get; set; }
        public int AssignmentCount { get; set; }
    }
}