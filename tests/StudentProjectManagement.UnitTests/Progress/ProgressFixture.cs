using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using StudentProjectManagement.Application.Common.Interfaces;
using StudentProjectManagement.Application.Progress.DTOs;
using StudentProjectManagement.Application.Progress.Interfaces;
using StudentProjectManagement.Domain.Entities;
using StudentProjectManagement.Domain.Enums;
using StudentProjectManagement.Infrastructure.Persistence;
using StudentProjectManagement.Infrastructure.Progress;

namespace StudentProjectManagement.UnitTests.Progress;

internal sealed class FixedTimeProvider : TimeProvider
{
    private DateTimeOffset _now;

    public FixedTimeProvider(DateTimeOffset now) => _now = now;

    public void Set(DateTimeOffset now) => _now = now;

    public override DateTimeOffset GetUtcNow() => _now;
}

/// <summary>
/// Dựng một dự án mẫu: 1 giảng viên hướng dẫn, 2 sinh viên đã Approved (Leader đăng ký sớm hơn Member),
/// 1 sinh viên ngoài nhóm và 1 giảng viên khác.
/// </summary>
internal sealed class ProgressFixture
{
    public static readonly DateTimeOffset Start = new(2026, 11, 19, 8, 0, 0, TimeSpan.Zero);

    public ApplicationDbContext Context { get; private set; } = null!;

    public FixedTimeProvider Time { get; } = new(Start);

    public Mock<IProgressNotifier> Notifier { get; } = new();

    public Guid SupervisorId { get; private set; }

    public Guid OtherLecturerId { get; private set; }

    public Guid LeaderId { get; private set; }

    public Guid MemberId { get; private set; }

    public Guid OutsiderId { get; private set; }

    public Guid TopicId { get; private set; }

    public static async Task<ProgressFixture> CreateAsync(TopicStatus status = TopicStatus.Assigned)
    {
        var fixture = new ProgressFixture();
        fixture.Context = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        await fixture.SeedAsync(status);
        return fixture;
    }

    public static ICurrentUserService MockUser(Guid id, string role)
    {
        var mock = new Mock<ICurrentUserService>();
        mock.Setup(s => s.UserId).Returns(id);
        mock.Setup(s => s.Role).Returns(role);
        mock.Setup(s => s.IsAuthenticated).Returns(true);
        return mock.Object;
    }

    private static ApplicationDbContext CreateDbContext(ICurrentUserService currentUser)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new ApplicationDbContext(options, currentUser);
    }

    private async Task SeedAsync(TopicStatus status)
    {
        SupervisorId = Guid.NewGuid();
        OtherLecturerId = Guid.NewGuid();
        LeaderId = Guid.NewGuid();
        MemberId = Guid.NewGuid();
        OutsiderId = Guid.NewGuid();

        Context.Users.Add(new User { Id = SupervisorId, FullName = "Dr. Supervisor", Email = "sup@spm.local" });
        Context.Users.Add(new User { Id = OtherLecturerId, FullName = "Dr. Other", Email = "other@spm.local" });
        Context.Users.Add(new User { Id = LeaderId, FullName = "Leader Student", Email = "leader@spm.local" });
        Context.Users.Add(new User { Id = MemberId, FullName = "Member Student", Email = "member@spm.local" });
        Context.Users.Add(new User { Id = OutsiderId, FullName = "Outsider Student", Email = "out@spm.local" });

        var topic = new Topic
        {
            Title = "Graduation Thesis Management",
            Description = "Desc",
            Major = "SE",
            Domain = "Web",
            MaxSlots = 3,
            CurrentSlots = 2,
            Status = status,
            SupervisorId = SupervisorId
        };
        TopicId = topic.Id;
        Context.Topics.Add(topic);

        Context.TopicRegistrations.Add(new TopicRegistration
        {
            TopicId = topic.Id,
            StudentId = LeaderId,
            ProposalUrl = "https://github.com/team/proposal",
            Status = RegistrationStatus.Approved,
            CreatedAt = Start.AddDays(-5)
        });
        Context.TopicRegistrations.Add(new TopicRegistration
        {
            TopicId = topic.Id,
            StudentId = MemberId,
            ProposalUrl = "https://github.com/team/proposal",
            Status = RegistrationStatus.Approved,
            CreatedAt = Start.AddDays(-3)
        });

        await Context.SaveChangesAsync();
    }

    // ----- service factories -------------------------------------------------

    public ProjectAccessService Access(Guid userId, string role) =>
        new(Context, MockUser(userId, role));

    public MilestoneService Milestones(Guid userId, string role)
    {
        var user = MockUser(userId, role);
        return new MilestoneService(Context, user, new ProjectAccessService(Context, user), Notifier.Object, Time);
    }

    public TaskService Tasks(Guid userId, string role)
    {
        var user = MockUser(userId, role);
        return new TaskService(Context, user, new ProjectAccessService(Context, user), Notifier.Object, Time);
    }

    public TaskFeedbackService Feedback(Guid userId, string role)
    {
        var user = MockUser(userId, role);
        return new TaskFeedbackService(Context, user, new ProjectAccessService(Context, user), Notifier.Object, Time);
    }

    public ProgressService Progress(Guid userId, string role)
    {
        var user = MockUser(userId, role);
        return new ProgressService(Context, user, new ProjectAccessService(Context, user), Notifier.Object, Time);
    }

    // ----- scenario helpers ----------------------------------------------------

    public Task<MilestoneDto> NewMilestoneAsync(string title = "Milestone 1", int deadlineInDays = 10) =>
        Milestones(SupervisorId, "Lecturer").CreateMilestoneAsync(TopicId, new CreateMilestoneRequest
        {
            Title = title,
            Description = "Milestone description",
            Deadline = Start.AddDays(deadlineInDays)
        });

    public Task<ProjectTaskDto> NewTaskAsync(Guid milestoneId, string title = "Task 1", int deadlineInDays = 5, int weight = 1, bool includeLeader = false)
    {
        var assignees = new List<TaskAssigneeRequest>
        {
            new() { StudentId = MemberId, IsPrimary = true }
        };

        if (includeLeader)
        {
            assignees.Add(new TaskAssigneeRequest { StudentId = LeaderId, IsPrimary = false });
        }

        return Tasks(SupervisorId, "Lecturer").CreateTaskAsync(milestoneId, new CreateTaskRequest
        {
            Title = title,
            Description = "Task description",
            Deadline = Start.AddDays(deadlineInDays),
            Weight = weight,
            Assignees = assignees
        });
    }

    public Task<ProjectTaskDto> MemberWorkAsync(ProjectTaskDto task, int percent) =>
        Tasks(MemberId, "Student").UpdateTaskProgressAsync(task.Id, new UpdateTaskProgressRequest
        {
            Status = ProjectTaskStatus.InProgress,
            ProgressPercent = percent,
            ResultNote = "Work done",
            EvidenceUrl = "https://github.com/team/repo/pull/1",
            RowVersion = task.RowVersion
        });

    public async Task<ProjectTaskDto> CompleteTaskAsync(ProjectTaskDto task)
    {
        var worked = await MemberWorkAsync(task, 100);
        var submitted = await Tasks(LeaderId, "Student").SubmitForReviewAsync(worked.Id,
            new SubmitTaskReviewRequest { RowVersion = worked.RowVersion });
        return await Tasks(SupervisorId, "Lecturer").ReviewTaskAsync(submitted.Id,
            new ReviewTaskRequest { Decision = ProjectTaskStatus.Completed, Comment = "Looks good.", RowVersion = submitted.RowVersion });
    }
}
