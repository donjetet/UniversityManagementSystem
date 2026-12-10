using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using UniversityManagementSystem.Data;
using UniversityManagementSystem.Models;

namespace UniversityManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _context;

        public AdminController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        // GET: /Admin
        public IActionResult Index()
        {
            var users = _userManager.Users;
            return View(users);
        }

        // GET: /Admin/CreateUser
        [HttpGet]
        public IActionResult CreateUser()
        {
            return View();
        }

        // POST: /Admin/CreateUser
        [HttpPost]
        public async Task<IActionResult> CreateUser(string email, string password, string role)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(role))
            {
                ViewBag.Error = "Ju lutem plotësoni të gjitha fushat.";
                return View();
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                Role = role
            };

            var result = await _userManager.CreateAsync(user, password);

            if (result.Succeeded)
            {
                // Sigurohemi që roli ekziston
                if (!await _roleManager.RoleExistsAsync(role))
                {
                    await _roleManager.CreateAsync(new IdentityRole(role));
                }

                await _userManager.AddToRoleAsync(user, role);

                // Krijo profile sipas rolit
                if (role == "Student")
                {
                    var studentProfile = new StudentProfile
                    {
                        UserId = user.Id,
                        FullName = user.UserName
                    };
                    _context.Students.Add(studentProfile);
                }
                else if (role == "Professor")
                {
                    var professorProfile = new ProfessorProfile
                    {
                        UserId = user.Id,
                        FullName = user.UserName
                    };
                    _context.Professors.Add(professorProfile);
                }

                await _context.SaveChangesAsync();

                return RedirectToAction("Index");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user != null)
            {
                await _userManager.DeleteAsync(user);
            }
            return RedirectToAction("Index");
        }

        // GET: /Admin/ResetPassword/5
        [HttpGet]
        public async Task<IActionResult> ResetPassword(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();
            return View(user);
        }

        // POST: /Admin/ResetPassword/5
        [HttpPost]
        public async Task<IActionResult> ResetPassword(string id, string newPassword)
        {
            if (string.IsNullOrEmpty(newPassword))
            {
                ViewBag.Error = "Password nuk mund të jetë bosh.";
                var existingUser = await _userManager.FindByIdAsync(id);
                return View(existingUser);
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, newPassword);

            if (result.Succeeded)
            {
                return RedirectToAction("Index");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(user);
        }

        public async Task<IActionResult> Courses()
        {
            var courses = await _context.Courses
             .Include(c => c.Professor)
             .Include(c => c.Department)
             .Include(c => c.Enrollments)
                 .ThenInclude(e => e.Student)
             .ToListAsync();


            return View(courses);
        }
    }
}
