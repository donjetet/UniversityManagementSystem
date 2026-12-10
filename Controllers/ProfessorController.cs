using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using UniversityManagementSystem.Data;
using UniversityManagementSystem.Email;
using UniversityManagementSystem.Models;

namespace UniversityManagementSystem.Controllers
{
    [Authorize(Roles = "Professor")]
    public class ProfessorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _emailService;

        public ProfessorController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IEmailService emailService)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
        }

        private async Task<List<ProfessorCourseViewModel>> GetCoursesFromSP(string professorUserId)
        {
            var courses = new List<ProfessorCourseViewModel>();

            var connection = _context.Database.GetDbConnection();
            await using (connection)
            {
                await connection.OpenAsync();

                using var command = connection.CreateCommand();
                command.CommandText = "GetAllCourses"; // replace with your SP name
                command.CommandType = System.Data.CommandType.StoredProcedure;

                // Add parameter if your SP expects professorUserId
                var param = new SqlParameter("@ProfessorUserId", professorUserId);
                command.Parameters.Add(param);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    courses.Add(new ProfessorCourseViewModel
                    {
                        Id = reader.GetInt32(reader.GetOrdinal("Id")),
                        Title = reader.GetString(reader.GetOrdinal("Title")),
                        EnrollmentCount = reader.GetInt32(reader.GetOrdinal("EnrollmentCount")),
                        AssignmentCount = reader.GetInt32(reader.GetOrdinal("AssignmentCount"))
                    });
                }
            }

            return courses;
        }
        // GET: Professor/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var courses = await GetCoursesFromSP(userId);

            return View(courses);
        }

        // GET: Professor/CreateCourse
        [Authorize(Roles = "Professor")]
        public IActionResult CreateCourse()
        {
            ViewBag.DepartmentId = new SelectList(_context.Departments, "Id", "Name");
            return View();
        }


        // POST: Professor/CreateCourse
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Professor")]
        public async Task<IActionResult> CreateCourse(Course course)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var professor = await _context.Professors.FirstOrDefaultAsync(p => p.UserId == userId);
            if (professor == null) return Unauthorized();

            course.ProfessorId = professor.Id;

            ViewBag.DepartmentId = new SelectList(_context.Departments, "Id", "Name", course.DepartmentId);

            if (!ModelState.IsValid)
            {
                return View(course);
            }

            _context.Courses.Add(course);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Dashboard));
        }

        // GET: Professor/StudentsInCourse/5
        public async Task<IActionResult> StudentsInCourse(int id)
        {
            var course = await _context.Courses
                .Include(c => c.Enrollments)
                .ThenInclude(e => e.Student)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (course == null) return NotFound();

            return View(course);
        }

        // POST: Professor/DeleteCourse/1
        [HttpPost]
        public async Task<IActionResult> DeleteCourse(int id)
        {
            // Optional: check if the course belongs to the professor
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var course = await _context.Courses.FirstOrDefaultAsync(c => c.Id == id && c.Professor.UserId == userId);

            if (course == null) return NotFound();

            var courseIdParam = new SqlParameter("@CourseId", id);
            var newTitleParam = new SqlParameter("@NewTitle", DBNull.Value);
            var actionParam = new SqlParameter("@Action", "DELETE");

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC UpdateOrDeleteCourse @CourseId, @NewTitle, @Action",
                courseIdParam, newTitleParam, actionParam);

            return RedirectToAction(nameof(Dashboard));
        }

        // GET: Professor/CreateAssignment
        [HttpGet]
        public async Task<IActionResult> CreateAssignment()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Gjej profesorin aktual dhe kurset e tij
            var professor = await _context.Professors
                .Include(p => p.Courses)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (professor == null) return Unauthorized();

            // Dropdown me kurset e profesorit
            ViewBag.CourseId = new SelectList(professor.Courses, "Id", "Title");
            return View();
        }

        // POST: Professor/CreateAssignment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAssignment(Assignment assignment)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var professor = await _context.Professors
                .Include(p => p.Courses)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (professor == null) return Unauthorized();

            // Kontrollo nëse kursi i përket profesorit
            if (!professor.Courses.Any(c => c.Id == assignment.CourseId))
                return Forbid();

            if (!ModelState.IsValid)
            {
                // Ngarko përsëri dropdown në rast gabimi
                ViewBag.CourseId = new SelectList(professor.Courses, "Id", "Title", assignment.CourseId);
                return View(assignment);
            }

            // Ruaj assignment në DB
            _context.Assignments.Add(assignment);
            await _context.SaveChangesAsync();


            // --- SEND EMAILS TO ENROLLED STUDENTS ---
            var students = await _context.Enrollments
              .Where(e => e.CourseId == assignment.CourseId)
              .Include(e => e.Student)
                  .ThenInclude(s => s.User)
              .Select(e => e.Student.User)
              .ToListAsync();

            var course = await _context.Courses.FindAsync(assignment.CourseId);
            string subject = $"New assignment: {assignment.Title} for {course?.Title}";
            string bodyTemplate = $@"
            <p>Dear student,</p>
            <p>A new assignment has been posted for <strong>{course?.Title}</strong>:</p>
            <ul>
                <li><strong>Title:</strong> {assignment.Title}</li>
                <li><strong>Due:</strong> {assignment.DueDate:yyyy-MM-dd}</li>
            </ul>
            <p>{assignment.Description}</p>
            <p>Please log in to the system to see details and submit your work.</p>
            <p>Regards,<br/>{professor?.FullName ?? "Your Professor"}</p>";

            var emailTasks = students
                .Where(u => !string.IsNullOrEmpty(u.Email))
                .Select(u => _emailService.SendEmailAsync(u.Email, subject, bodyTemplate));

            try
            {
                await Task.WhenAll(emailTasks);
            }
            catch (Exception ex)
            {
                // Log the error (do not throw to user). Use logger if available.
                // _logger.LogError(ex, "Failed to send email notifications");
            }
            return RedirectToAction("Dashboard");
        }

        // GET: Professor/AssignmentsInCourse/5
        [HttpGet]
        public async Task<IActionResult> AssignmentsInCourse(int courseId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var professor = await _context.Professors
                .Include(p => p.Courses)
                    .ThenInclude(c => c.Assignments)
                        .ThenInclude(a => a.Submissions)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (professor == null) return Unauthorized();

            var course = professor.Courses.FirstOrDefault(c => c.Id == courseId);
            if (course == null) return Forbid();

            return View(course);
        }


        public async Task<IActionResult> ViewSubmissions(int assignmentId)
        {
            var assignment = await _context.Assignments
                .Include(a => a.Submissions)
                    .ThenInclude(s => s.Student)
                .FirstOrDefaultAsync(a => a.Id == assignmentId);

            if (assignment == null) return NotFound();

            return View(assignment);
        }


    }
}
