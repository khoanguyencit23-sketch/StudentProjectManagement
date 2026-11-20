using Microsoft.EntityFrameworkCore;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Admin;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;

namespace StudentProjectManagement.UnitTests.SystemSettings;

public sealed class AdminSystemSettingsServiceTests
{
    private static ApplicationDbContext CreateContext()
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(x => x.UserId).Returns((Guid?)null);
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options, currentUser.Object);
    }

    [Fact]
    public async Task GetAsync_ReturnsCurrentDefaults_WhenSettingsHaveNotBeenPersisted()
    {
        await using var db = CreateContext();
        var service = new AdminSystemSettingsService(db);

        var result = await service.GetAsync();

        Assert.Equal("Capstone Project Management System", result.SystemName);
        Assert.Equal("Eastern International University", result.University);
        Assert.Equal("cpms@eiu.edu.vn", result.ContactEmail);
        Assert.Equal(2, result.MinMembers);
        Assert.Equal(4, result.MaxMembers);
        Assert.True(result.EmailNotifications);
    }

    [Fact]
    public async Task UpdateAsync_PersistsSettingsAndWritesAuditLog()
    {
        await using var db = CreateContext();
        db.SystemSettings.Add(new SystemSetting { Id = SystemSetting.SingletonId });
        await db.SaveChangesAsync();
        var service = new AdminSystemSettingsService(db);
        var actorId = Guid.NewGuid();
        var request = new UpdateSystemSettingsRequest
        {
            SystemName = "CPMS Test",
            University = "Eastern International University",
            ContactEmail = "cpms@eiu.edu.vn",
            AcademicYear = "2026-2027",
            Semester = "Spring 2027",
            RegistrationStart = new DateOnly(2027, 1, 5),
            RegistrationEnd = new DateOnly(2027, 2, 5),
            MinMembers = 2,
            MaxMembers = 5,
            ProposalDeadline = new DateOnly(2027, 2, 15),
            FinalReportDeadline = new DateOnly(2027, 6, 15),
            EmailNotifications = false,
            ApplicationNotifications = true,
            DeadlineReminders = true,
            SystemAnnouncements = true
        };

        var updated = await service.UpdateAsync(request, actorId);
        var reloaded = await service.GetAsync();
        var audit = await db.AuditLogs.SingleAsync();

        Assert.Equal("CPMS Test", updated.SystemName);
        Assert.Equal("CPMS Test", reloaded.SystemName);
        Assert.Equal(new DateOnly(2027, 1, 5), reloaded.RegistrationStart);
        Assert.Equal(5, reloaded.MaxMembers);
        Assert.False(reloaded.EmailNotifications);
        Assert.True(reloaded.SystemAnnouncements);
        Assert.Equal(actorId, audit.ActorUserId);
        Assert.Equal("SYSTEM_SETTINGS_UPDATED", audit.Action);
        Assert.Equal("SystemSettings", audit.EntityName);
        Assert.NotNull(audit.BeforeData);
        Assert.NotNull(audit.AfterData);
    }

    [Fact]
    public async Task UpdateAsync_RejectsRegistrationEndBeforeStart()
    {
        await using var db = CreateContext();
        var service = new AdminSystemSettingsService(db);
        var request = new UpdateSystemSettingsRequest
        {
            SystemName = "CPMS Test",
            University = "Eastern International University",
            ContactEmail = "cpms@eiu.edu.vn",
            AcademicYear = "2026-2027",
            Semester = "Fall 2026",
            RegistrationStart = new DateOnly(2026, 12, 20),
            RegistrationEnd = new DateOnly(2026, 12, 1),
            MinMembers = 2,
            MaxMembers = 4,
            ProposalDeadline = new DateOnly(2026, 12, 25),
            FinalReportDeadline = new DateOnly(2027, 5, 30)
        };

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateAsync(request, null));
        Assert.Empty(await db.SystemSettings.ToListAsync());
    }

    [Fact]
    public async Task UpdateAsync_RejectsMaximumTeamSizeBelowMinimum()
    {
        await using var db = CreateContext();
        var service = new AdminSystemSettingsService(db);
        var request = new UpdateSystemSettingsRequest
        {
            SystemName = "CPMS Test",
            University = "Eastern International University",
            ContactEmail = "cpms@eiu.edu.vn",
            AcademicYear = "2026-2027",
            Semester = "Fall 2026",
            RegistrationStart = new DateOnly(2026, 11, 20),
            RegistrationEnd = new DateOnly(2026, 12, 20),
            MinMembers = 4,
            MaxMembers = 2,
            ProposalDeadline = new DateOnly(2026, 12, 25),
            FinalReportDeadline = new DateOnly(2027, 5, 30)
        };

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateAsync(request, null));
        Assert.Empty(await db.SystemSettings.ToListAsync());
    }
}
