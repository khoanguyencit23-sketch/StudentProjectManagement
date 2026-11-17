using StudentProjectManagement.Application.Milestones.DTOs;
using StudentProjectManagement.Domain.Entities;
using StudentProjectManagement.Domain.Enums;
using StudentProjectManagement.Infrastructure.Milestones;
using static StudentProjectManagement.UnitTests.Milestones.MilestoneTestHelpers;

namespace StudentProjectManagement.UnitTests.Milestones;

public sealed class MilestoneServiceTests
{
    [Fact]
    public async Task CreateMilestoneAsync_ShouldSucceed_WhenSupervisorCreatesMidterm()
    {
        await using var context = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(context, Now.AddDays(3));

        var service = new MilestoneService(context, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));
        var result = await service.CreateMilestoneAsync(new CreateMilestoneRequest
        {
            TopicId = seed.TopicId,
            Type = MilestoneType.Midterm,
            Title = "Midterm report",
            Deadline = Now.AddDays(30)
        });

        Assert.Equal(MilestoneType.Midterm, result.Type);
        Assert.False(result.IsOverdue);
    }

    [Fact]
    public async Task CreateMilestoneAsync_ShouldThrowArgumentException_WhenDeadlineIsInThePast()
    {
        await using var context = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(context, Now.AddDays(3));

        var service = new MilestoneService(context, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateMilestoneAsync(new CreateMilestoneRequest
        {
            TopicId = seed.TopicId,
            Type = MilestoneType.Final,
            Title = "Final",
            Deadline = Now.AddDays(-1)
        }));
    }

    [Fact]
    public async Task CreateMilestoneAsync_ShouldThrowInvalidOperationException_WhenTypeAlreadyExists()
    {
        await using var context = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(context, Now.AddDays(3)); // đã có Proposal

        var service = new MilestoneService(context, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateMilestoneAsync(new CreateMilestoneRequest
        {
            TopicId = seed.TopicId,
            Type = MilestoneType.Proposal,
            Title = "Duplicate",
            Deadline = Now.AddDays(10)
        }));
    }

    [Fact]
    public async Task CreateMilestoneAsync_ShouldThrowUnauthorizedAccessException_WhenLecturerIsNotSupervisor()
    {
        await using var context = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(context, Now.AddDays(3));

        var service = new MilestoneService(context, MockUser(Guid.NewGuid(), "Lecturer"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CreateMilestoneAsync(new CreateMilestoneRequest
        {
            TopicId = seed.TopicId,
            Type = MilestoneType.Final,
            Title = "Final",
            Deadline = Now.AddDays(10)
        }));
    }

    [Fact]
    public async Task UpdateMilestoneAsync_ShouldThrowArgumentException_WhenDeadlineIsNotInTheFuture()
    {
        await using var context = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(context, Now.AddDays(3));

        var service = new MilestoneService(context, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        // Đúng bằng thời điểm hiện tại cũng bị từ chối (request.Deadline <= now).
        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateMilestoneAsync(seed.MilestoneId,
            new UpdateMilestoneRequest { Title = "Proposal", Deadline = Now }));

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateMilestoneAsync(seed.MilestoneId,
            new UpdateMilestoneRequest { Title = "Proposal", Deadline = Now.AddDays(-1) }));
    }

    [Fact]
    public async Task UpdateMilestoneAsync_ShouldSucceed_WhenDeadlineIsInTheFuture()
    {
        await using var context = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(context, Now.AddDays(3));

        var service = new MilestoneService(context, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));
        var result = await service.UpdateMilestoneAsync(seed.MilestoneId,
            new UpdateMilestoneRequest { Title = "Proposal (extended)", Deadline = Now.AddDays(10) });

        Assert.Equal("Proposal (extended)", result.Title);
        Assert.Equal(Now.AddDays(10), result.Deadline);
    }

    [Fact]
    public async Task DeleteMilestoneAsync_ShouldThrowInvalidOperationException_WhenSubmissionsExist()
    {
        await using var context = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(context, Now.AddDays(3));
        context.Submissions.Add(new Submission
        {
            MilestoneId = seed.MilestoneId,
            StudentId = seed.StudentId,
            SubmissionUrl = "https://github.com/a/b"
        });
        await context.SaveChangesAsync();

        var service = new MilestoneService(context, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteMilestoneAsync(seed.MilestoneId));
    }

    [Fact]
    public async Task GetTopicProgressAsync_ShouldReturnFiftyPercent_WhenOneOfTwoMilestonesApproved()
    {
        await using var context = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(context, Now.AddDays(3));

        context.Milestones.Add(new Milestone
        {
            TopicId = seed.TopicId,
            Type = MilestoneType.Midterm,
            Title = "Midterm",
            Deadline = Now.AddDays(30)
        });
        context.Submissions.Add(new Submission
        {
            MilestoneId = seed.MilestoneId,
            StudentId = seed.StudentId,
            SubmissionUrl = "https://github.com/a/b",
            Status = SubmissionStatus.Approved
        });
        await context.SaveChangesAsync();

        var service = new MilestoneService(context, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));
        var progress = await service.GetTopicProgressAsync(seed.TopicId);

        Assert.Equal(2, progress.TotalMilestones);
        var student = Assert.Single(progress.Students);
        Assert.Equal(1, student.ApprovedCount);
        Assert.Equal(50.0, student.CompletionPercent);
        Assert.Contains(student.Milestones, m => m.Status == "NotSubmitted");
    }

    [Fact]
    public async Task GetTopicProgressAsync_ShouldThrowUnauthorizedAccessException_WhenStudentIsNotMember()
    {
        await using var context = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(context, Now.AddDays(3));

        var service = new MilestoneService(context, MockUser(Guid.NewGuid(), "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetTopicProgressAsync(seed.TopicId));
    }
}
