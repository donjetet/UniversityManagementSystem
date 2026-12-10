# University Management System

A full-stack ASP.NET Core MVC app with separate admin, professor and student roles: courses, enrollment, assignments and submissions.

- **Admins** create accounts and reset passwords.
- **Professors** create courses and assignments, see who is enrolled, and review submissions.
- **Students** enroll in courses, submit assignments, and follow their work from a personal dashboard.
- When a professor posts an assignment, every enrolled student gets an email.

## Stack

C# · ASP.NET Core 8 MVC and Razor · ASP.NET Core Identity · Entity Framework Core (code-first migrations) · SQL Server

## Running it locally

Requirements: the .NET 8 SDK and SQL Server LocalDB (installed with Visual Studio).

1. **Create the database**

   ```bash
   dotnet ef database update
   ```

2. **Set the first admin account.** Credentials are never stored in the repository. In development they live in [user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets):

   ```bash
   dotnet user-secrets set "SeedAdmin:Email" "admin@example.com"
   dotnet user-secrets set "SeedAdmin:Password" "<choose a password>"
   ```

   The admin account is created on first start. Without `SeedAdmin:Password`, the app starts without one and logs a warning.

3. **Email (optional).** Assignment emails go through SMTP, set up for a [Mailtrap](https://mailtrap.io) sandbox by default:

   ```bash
   dotnet user-secrets set "EmailSettings:Username" "<SMTP username>"
   dotnet user-secrets set "EmailSettings:Password" "<SMTP password>"
   ```

   Without these, everything else works and emails are skipped with a warning in the log.

4. **Run**

   ```bash
   dotnet run
   ```

Outside development, set the same values as environment variables, for example `SeedAdmin__Password` and `EmailSettings__Password`.
