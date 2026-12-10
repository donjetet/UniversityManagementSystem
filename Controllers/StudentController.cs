using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityManagementSystem.Data;
using UniversityManagementSystem.Models;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;

namespace UniversityManagementSystem.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public StudentController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Student/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            // Gjej përdoruesin aktual
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var student = await _context.Students
                .Include(s => s.Enrollments)
                    .ThenInclude(e => e.Course)
                        .ThenInclude(c => c.Professor)
                .FirstOrDefaultAsync(s => s.UserId == userId);

            if (student == null) return NotFound();

            // Merr të gjitha kurset ku student nuk është regjistruar
            var enrolledCourseIds = student.Enrollments.Select(e => e.CourseId).ToList();
            var availableCourses = await _context.Courses
                .Include(c => c.Professor)
                .Where(c => !enrolledCourseIds.Contains(c.Id))
                .ToListAsync();

            var model = new StudentDashboardViewModel
            {
                Student = student,
                EnrolledCourses = student.Enrollments.Select(e => e.Course).ToList(),
                AvailableCourses = availableCourses
            };

            return View(model);
        }

        // POST: Student/Enroll/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Enroll(int courseId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == userId);
            if (student == null) return NotFound();

            // Kontrollo nëse është regjistruar më parë
            var exists = await _context.Enrollments
                .AnyAsync(e => e.StudentId == student.Id && e.CourseId == courseId);

            if (!exists)
            {
                var enrollment = new Enrollment
                {
                    StudentId = student.Id,
                    CourseId = courseId
                };
                _context.Enrollments.Add(enrollment);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Dashboard));
        }

        // POST: Student/Unenroll/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unenroll(int courseId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == userId);
            if (student == null) return NotFound();

            var enrollment = await _context.Enrollments
                .FirstOrDefaultAsync(e => e.StudentId == student.Id && e.CourseId == courseId);

            if (enrollment != null)
            {
                _context.Enrollments.Remove(enrollment);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Dashboard));
        }

        // GET: Student/Assignments
        public async Task<IActionResult> Assignments()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var student = await _context.Students
                .Include(s => s.Enrollments)
                    .ThenInclude(e => e.Course)
                        .ThenInclude(c => c.Assignments)
                .FirstOrDefaultAsync(s => s.UserId == userId);

            if (student == null) return NotFound();

            // Get all assignments from enrolled courses
            var assignments = student.Enrollments
                .SelectMany(e => e.Course.Assignments)
                .ToList();

            return View(assignments);
        }

        public async Task<IActionResult> AssignmentDetails(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var student = await _context.Students
                .Include(s => s.Enrollments)
                .FirstOrDefaultAsync(s => s.UserId == userId);

            if (student == null) return NotFound();

            var assignment = await _context.Assignments
                .Include(a => a.Course)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (assignment == null) return NotFound();

            // Check if student is enrolled in the course
            if (!student.Enrollments.Any(e => e.CourseId == assignment.CourseId))
                return Forbid();

            // Check if already submitted
            var existingSubmission = await _context.Submissions
                .FirstOrDefaultAsync(s => s.AssignmentId == id && s.StudentId == student.Id);

            ViewBag.HasSubmitted = existingSubmission != null;
            ViewBag.ExistingSubmission = existingSubmission;

            return View(assignment);
        }

        // POST: Student/SubmitAssignment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitAssignment(int assignmentId, string content)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.UserId == userId);

            if (student == null) return NotFound();

            var assignment = await _context.Assignments.FindAsync(assignmentId);
            if (assignment == null) return NotFound();

            // Check if already submitted
            var existing = await _context.Submissions
                .FirstOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == student.Id);

            if (existing != null)
            {
                ModelState.AddModelError("", "You have already submitted this assignment.");
                return RedirectToAction("AssignmentDetails", new { id = assignmentId });
            }

            var submission = new Submission
            {
                AssignmentId = assignmentId,
                StudentId = student.Id,
                Content = content,
                SubmittedAt = DateTime.UtcNow
            };

            _context.Submissions.Add(submission);
            await _context.SaveChangesAsync();

            return RedirectToAction("AssignmentDetails", new { id = assignmentId });
        }

    }
}
