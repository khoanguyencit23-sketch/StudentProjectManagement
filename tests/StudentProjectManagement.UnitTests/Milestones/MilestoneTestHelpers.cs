using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Domain.Entities;
using StudentProjectManagement.Domain.Enums;
using StudentProjectManagement.Infrastructure.Persistence;

namespace StudentProjectManagement.UnitTests.Milestones;

internal sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;

    public FixedTimeProvider(DateTimeOffset now) => _now = now;

    public override DateTimeOffset GetUtcNow() => _now;
}

internal sealed record Seed(Guid SupervisorId, Guid StudentId, Guid TopicId, Guid MilestoneId);

internal static class MilestoneTestHelpers
{
    public static readonly DateTimeOffset Now = new(2026, 11, 16, 8, 0, 0, TimeSpan.Zero);

    public static ICurrentUserService MockUser(Guid id, string role)
    {
        var mock = new Mock<ICurrentUserService>();
        mock.Setup(s => s.UserId).Returns(id);
        mock.Setup(s => s.Role).Returns(role);
        mock.Setup(s => s.IsAuthenticated).Returns(true);
        return mock.Object;
    }

    public static ApplicationDbContext CreateDbContext(ICurrentUserService currentUser)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new ApplicationDbContext(options, currentUser);
    }

    /// <summary>Tạo giảng viên, sinh viên (đã Approved vào đề tài), đề tài và một milestone Proposal.</summary>
    public static async Task<Seed> SeedAsync(
        ApplicationDbContext context,
        DateTimeOffset deadline,
        bool studentApproved = true)
    {
        var supervisorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();

        context.Users.Add(new User { Id = supervisorId, FullName = "Dr. Supervisor", Email = "sup@spm.local" });
        context.Users.Add(new User { Id = studentId, FullName = "Student A", Email = "a@spm.local" });

        var topic = new Topic
        {
            Title = "Topic 1",
            Description = "Desc",
            Major = "SE",
            Domain = "AI",
            MaxSlots = 2,
            CurrentSlots = studentApproved ? 1 : 0,
            SupervisorId = supervisorId
        };
        context.Topics.Add(topic);

        context.TopicRegistrations.Add(new TopicRegistration
        {
            TopicId = topic.Id,
            StudentId = studentId,
            ProposalUrl = "https://github.com/a/b",
            Status = studentApproved ? RegistrationStatus.Approved : RegistrationStatus.Pending
        });

        var milestone = new Milestone
        {
            TopicId = topic.Id,
            Type = MilestoneType.Proposal,
            Title = "Proposal",
            Deadline = deadline
        };
        context.Milestones.Add(milestone);

        await context.SaveChangesAsync();
        return new Seed(supervisorId, studentId, topic.Id, milestone.Id);
    }
}
