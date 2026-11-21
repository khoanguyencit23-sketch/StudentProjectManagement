using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(
        ApplicationDbContext dbContext,
        bool isDevelopment,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var roleDefinitions = new[]
        {
            new { Name = nameof(UserRole.Admin), Description = "System administrator" },
            new { Name = nameof(UserRole.Lecturer), Description = "Project supervisor / lecturer" },
            new { Name = nameof(UserRole.Student), Description = "Student account" }
        };

        foreach (var definition in roleDefinitions)
        {
            if (!await dbContext.Roles.AnyAsync(x => x.Name == definition.Name, cancellationToken))
            {
                dbContext.Roles.Add(new Role
                {
                    Name = definition.Name,
                    Description = definition.Description
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // Seed the local demo university in Development. Production universities are managed by Admin APIs.
        if (isDevelopment)
        {
            var university = await dbContext.Universities
                .Include(x => x.EmailDomains)
                .SingleOrDefaultAsync(x => x.Name == "Eastern International University", cancellationToken);

            if (university is null)
            {
                university = new University
                {
                    Name = "Eastern International University",
                    IsActive = true
                };
                university.EmailDomains.Add(new UniversityEmailDomain
                {
                    Domain = "eiu.edu.vn",
                    NormalizedDomain = "eiu.edu.vn",
                    IsActive = true
                });
                dbContext.Universities.Add(university);
            }
            else if (!university.EmailDomains.Any(x => x.NormalizedDomain == "eiu.edu.vn"))
            {
                university.EmailDomains.Add(new UniversityEmailDomain
                {
                    Domain = "eiu.edu.vn",
                    NormalizedDomain = "eiu.edu.vn",
                    IsActive = true
                });
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // Seed canonical Topic Categories without replacing Auth/University bootstrap behavior.
        var categoryNames = new[]
        {
            "Web Development",
            "Mobile App",
            "Artificial Intelligence",
            "Data Science",
            "Cloud & DevOps",
            "IoT",
            "Cybersecurity"
        };
        foreach (var categoryName in categoryNames)
        {
            if (!await dbContext.Categories.AnyAsync(x => x.Name == categoryName, cancellationToken))
                dbContext.Categories.Add(new Category { Name = categoryName });
        }
        await dbContext.SaveChangesAsync(cancellationToken);

        var adminName = configuration["BootstrapAdmin:FullName"]?.Trim();
        var adminEmail = configuration["BootstrapAdmin:Email"]?.Trim();
        var adminPassword = configuration["BootstrapAdmin:Password"];
        var hasAnyBootstrapValue = !string.IsNullOrWhiteSpace(adminName) ||
                                  !string.IsNullOrWhiteSpace(adminEmail) ||
                                  !string.IsNullOrWhiteSpace(adminPassword);

        if (!hasAnyBootstrapValue)
            return;

        if (string.IsNullOrWhiteSpace(adminName) || string.IsNullOrWhiteSpace(adminEmail) ||
            string.IsNullOrWhiteSpace(adminPassword) ||
            !new EmailAddressAttribute().IsValid(adminEmail) ||
            adminPassword.Length < 12 ||
            !adminPassword.Any(char.IsUpper) ||
            !adminPassword.Any(char.IsLower) ||
            !adminPassword.Any(char.IsDigit))
        {
            throw new InvalidOperationException(
                "BootstrapAdmin requires a valid full name, email, and a password of at least 12 characters containing uppercase, lowercase, and a number.");
        }

        var normalizedEmail = adminEmail.ToUpperInvariant();
        if (await dbContext.Users.AnyAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken))
            return;

        var adminRole = await dbContext.Roles.SingleAsync(x => x.Name == nameof(UserRole.Admin), cancellationToken);
        var admin = new User
        {
            FullName = adminName,
            Email = adminEmail,
            NormalizedEmail = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword, 12),
            EmailVerificationStatus = EmailVerificationStatus.Verified,
            ApprovalStatus = ApprovalStatus.Approved,
            AccountStatus = AccountStatus.Active
        };
        admin.UserRoles.Add(new UserRoleAssignment { UserId = admin.Id, RoleId = adminRole.Id });
        dbContext.Users.Add(admin);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
