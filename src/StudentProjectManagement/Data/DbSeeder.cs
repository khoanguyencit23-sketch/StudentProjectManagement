using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;

namespace StudentProjectManagement.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(
        ApplicationDbContext dbContext,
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

        // Version 1 has one fixed institution. Seed it in every environment because
        // registration and Google sign-in always resolve to EIU.
        var eiuDomain = await dbContext.UniversityEmailDomains.IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.NormalizedDomain == InstitutionalEmailPolicy.Domain, cancellationToken);
        University university;
        if (eiuDomain is not null)
        {
            university = await dbContext.Universities.IgnoreQueryFilters()
                .SingleAsync(x => x.Id == eiuDomain.UniversityId, cancellationToken);
            university.Name = InstitutionalEmailPolicy.UniversityName;
            university.IsActive = true;
            university.IsDeleted = false;
            eiuDomain.Domain = InstitutionalEmailPolicy.Domain;
            eiuDomain.NormalizedDomain = InstitutionalEmailPolicy.Domain;
            eiuDomain.IsActive = true;
            eiuDomain.IsDeleted = false;
        }
        else
        {
            university = await dbContext.Universities.IgnoreQueryFilters()
                .SingleOrDefaultAsync(x => x.Name == InstitutionalEmailPolicy.UniversityName, cancellationToken)
                ?? new University { Name = InstitutionalEmailPolicy.UniversityName, IsActive = true };
            university.Name = InstitutionalEmailPolicy.UniversityName;
            university.IsActive = true;
            university.IsDeleted = false;
            if (dbContext.Entry(university).State == EntityState.Detached)
                dbContext.Universities.Add(university);

            dbContext.UniversityEmailDomains.Add(new UniversityEmailDomain
            {
                University = university,
                Domain = InstitutionalEmailPolicy.Domain,
                NormalizedDomain = InstitutionalEmailPolicy.Domain,
                IsActive = true
            });
        }

        // Existing multi-university domains are retained as historical data but
        // are no longer accepted by the Version 1 registration flow.
        await dbContext.SaveChangesAsync(cancellationToken);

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
            !InstitutionalEmailPolicy.IsEiuEmail(adminEmail) ||
            adminPassword.Length < 12 ||
            !adminPassword.Any(char.IsUpper) ||
            !adminPassword.Any(char.IsLower) ||
            !adminPassword.Any(char.IsDigit))
        {
            throw new InvalidOperationException(
                "BootstrapAdmin requires a valid EIU email ending exactly in @eiu.edu.vn, a full name, and a password of at least 12 characters containing uppercase, lowercase, and a number.");
        }

        var normalizedEmail = adminEmail.ToUpperInvariant();
        var existingBootstrapAdmin = await dbContext.Users
            .Include(x => x.UserRoles).ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken);
        if (existingBootstrapAdmin is not null)
        {
            var isValidBootstrapAdmin = existingBootstrapAdmin.AccountStatus == AccountStatus.Active &&
                existingBootstrapAdmin.ApprovalStatus == ApprovalStatus.Approved &&
                existingBootstrapAdmin.EmailVerificationStatus == EmailVerificationStatus.Verified &&
                existingBootstrapAdmin.UserRoles.Any(x => x.Role.Name == nameof(UserRole.Admin));
            if (!isValidBootstrapAdmin)
                throw new InvalidOperationException("BootstrapAdmin email is already assigned to a non-Admin account. Use a dedicated EIU administrator email.");
            return;
        }

        var adminRole = await dbContext.Roles.SingleAsync(x => x.Name == nameof(UserRole.Admin), cancellationToken);
        var admin = new User
        {
            FullName = adminName,
            Email = adminEmail,
            NormalizedEmail = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword, 12),
            EmailVerificationStatus = EmailVerificationStatus.Verified,
            ApprovalStatus = ApprovalStatus.Approved,
            AccountStatus = AccountStatus.Active,
            UniversityId = university.Id
        };
        admin.UserRoles.Add(new UserRoleAssignment { UserId = admin.Id, RoleId = adminRole.Id });
        dbContext.Users.Add(admin);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
