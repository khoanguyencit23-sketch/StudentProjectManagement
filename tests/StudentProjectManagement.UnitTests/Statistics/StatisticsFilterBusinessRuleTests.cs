using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using StudentProjectManagement.Data;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using StudentProjectManagement.Services.Interfaces;
using StudentProjectManagement.DTOs.Statistics;

namespace StudentProjectManagement.UnitTests.Statistics;

public sealed class StatisticsFilterBusinessRuleTests
{
    private static ApplicationDbContext CreateDbContext()
    {
        var currentUser = new Mock<ICurrentUserService>();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ApplicationDbContext(options, currentUser.Object);
    }

    [Fact]
    public async Task GetTopicSummariesAsync_ShouldApplyAllSixFiltersConsistently()
    {
        await using var db = CreateDbContext();
        var supervisorId = Guid.NewGuid();
        var otherSupervisorId = Guid.NewGuid();
        var supervisor = new User { Id = supervisorId, FullName = "Supervisor A", Email = "a@example.test" };
        var otherSupervisor = new User { Id = otherSupervisorId, FullName = "Supervisor B", Email = "b@example.test" };
        var selectedCategory = new Category { Name = "Artificial Intelligence", IsActive = true };
        var otherCategory = new Category { Name = "Cybersecurity", IsActive = true };
        var selectedTopic = new Topic
        {
            Id = Guid.NewGuid(), Title = "Filtered Topic", Description = "Description", Major = "CS", Domain = "AI",
            MaxSlots = 3, SupervisorId = supervisorId, Supervisor = supervisor
        };
        var otherTopic = new Topic
        {
            Id = Guid.NewGuid(), Title = "Other Topic", Description = "Description", Major = "CS", Domain = "Security",
            MaxSlots = 3, SupervisorId = otherSupervisorId, Supervisor = otherSupervisor
        };
        var selectedRegistration = new TopicRegistration
        {
            Id = Guid.NewGuid(), TopicId = selectedTopic.Id, Topic = selectedTopic, StudentId = Guid.NewGuid(),
            ProposalUrl = "https://example.test/selected", Status = RegistrationStatus.Approved
        };
        var otherRegistration = new TopicRegistration
        {
            Id = Guid.NewGuid(), TopicId = otherTopic.Id, Topic = otherTopic, StudentId = Guid.NewGuid(),
            ProposalUrl = "https://example.test/other", Status = RegistrationStatus.Approved
        };
        var defenseDate = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);
        var committee = new DefenseCommittee
        {
            Id = Guid.NewGuid(), Name = "EIU Defense Day", DefenseDate = defenseDate,
            AcademicYear = "2026-2027", Semester = "Semester 1"
        };
        var otherCommittee = new DefenseCommittee
        {
            Id = Guid.NewGuid(), Name = "Other Defense Day", DefenseDate = defenseDate.AddDays(1),
            AcademicYear = "2025-2026", Semester = "Semester 2"
        };
        db.Users.AddRange(supervisor, otherSupervisor);
        db.Categories.AddRange(selectedCategory, otherCategory);
        db.Topics.AddRange(selectedTopic, otherTopic);
        db.TopicCategories.AddRange(
            new TopicCategory { TopicId = selectedTopic.Id, CategoryId = selectedCategory.Id },
            new TopicCategory { TopicId = otherTopic.Id, CategoryId = otherCategory.Id });
        db.TopicRegistrations.AddRange(selectedRegistration, otherRegistration);
        db.DefenseCommittees.AddRange(committee, otherCommittee);
        db.DefenseSlots.AddRange(
            new DefenseSlot { CommitteeId = committee.Id, Committee = committee, TopicRegistrationId = selectedRegistration.Id, TopicRegistration = selectedRegistration, ScheduledTime = defenseDate.AddHours(9), Room = "Room 1", Status = "Scheduled" },
            new DefenseSlot { CommitteeId = otherCommittee.Id, Committee = otherCommittee, TopicRegistrationId = otherRegistration.Id, TopicRegistration = otherRegistration, ScheduledTime = defenseDate.AddDays(1).AddHours(9), Room = "Room 2", Status = "Scheduled" });
        await db.SaveChangesAsync();

        var service = new StatisticsService(db, TimeProvider.System);
        var result = await service.GetTopicSummariesAsync(CancellationToken.None, new StatisticsFilterRequest
        {
            AcademicYear = "2026-2027",
            Semester = "Semester 1",
            DefenseDate = defenseDate.Date,
            SupervisorId = supervisorId,
            TopicId = selectedTopic.Id,
            CategoryId = selectedCategory.Id
        });

        var item = Assert.Single(result);
        Assert.Equal(selectedTopic.Id, item.TopicId);
        Assert.Equal("Filtered Topic", item.TopicTitle);
    }
}