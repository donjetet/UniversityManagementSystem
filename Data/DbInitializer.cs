using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;
using UniversityManagementSystem.Models;

namespace UniversityManagementSystem.Data
{
    public class DbInitializer
    {
        public static async Task Initialize(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

            // 1️⃣ Krijo role
            string[] roles = { "Admin", "Professor", "Student" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            // 2️⃣ Krijo adminin
            // The first admin's credentials come from configuration (user secrets
            // or environment variables), never from source code.
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            var logger = serviceProvider.GetRequiredService<ILogger<DbInitializer>>();
            var adminEmail = configuration["SeedAdmin:Email"] ?? "admin@example.com";
            var adminPassword = configuration["SeedAdmin:Password"];
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                if (string.IsNullOrWhiteSpace(adminPassword))
                {
                    logger.LogWarning("No admin account was created: set SeedAdmin:Password to create one.");
                }
                else
                {
                    adminUser = new ApplicationUser { UserName = "admin", Email = adminEmail };
                    var result = await userManager.CreateAsync(adminUser, adminPassword);
                    if (result.Succeeded)
                        await userManager.AddToRoleAsync(adminUser, "Admin");
                    else
                        logger.LogWarning("The admin account could not be created: {Errors}",
                            string.Join("; ", result.Errors.Select(e => e.Description)));
                }
            }

            // 3️⃣ Krijo departamente nëse nuk ka
            if (!context.Departments.Any())
            {
                var departments = new Department[]
                {
                    new Department { Name = "Computer Science" },
                    new Department { Name = "Mathematics" },
                    new Department { Name = "Physics" },
                    new Department { Name = "Chemistry" },
                    new Department { Name = "Biology" }
                };
                context.Departments.AddRange(departments);
                await context.SaveChangesAsync();
            }   
        }
    }
}
