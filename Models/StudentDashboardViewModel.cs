using System.Collections.Generic;

namespace UniversityManagementSystem.Models
{
    public class StudentDashboardViewModel
    {
        public StudentProfile Student { get; set; }
        public List<Course> EnrolledCourses { get; set; }
        public List<Course> AvailableCourses { get; set; }
    }
}
