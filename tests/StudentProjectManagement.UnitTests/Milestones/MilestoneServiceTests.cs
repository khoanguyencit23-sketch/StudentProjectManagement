using StudentProjectManagement.DTOs.Milestones;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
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
    public async Task CreateMilestoneAsync_ShouldRejectAdminBecauseAdminIsNotAProgressManager()
    {
        await using var context = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(context, Now.AddDays(3));
        var service = new MilestoneService(context, MockUser(Guid.NewGuid(), "Admin"), new FixedTimeProvider(Now));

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
        var createdAt = (await context.Milestones.FindAsync(seed.MilestoneId))!.CreatedAt;
        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateMilestoneAsync(seed.MilestoneId,
            new UpdateMilestoneRequest { Title = "Proposal", Deadline = Now, LastModifiedAt = createdAt }));

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateMilestoneAsync(seed.MilestoneId,
            new UpdateMilestoneRequest { Title = "Proposal", Deadline = Now.AddDays(-1), LastModifiedAt = createdAt }));
    }

    [Fact]
    public async Task UpdateMilestoneAsync_ShouldSucceed_WhenDeadlineIsInTheFuture()
    {
        await using var context = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(context, Now.AddDays(3));

        var service = new MilestoneService(context, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));
        var createdAt = (await context.Milestones.FindAsync(seed.MilestoneId))!.CreatedAt;
        var result = await service.UpdateMilestoneAsync(seed.MilestoneId,
            new UpdateMilestoneRequest { Title = "Proposal (extended)", Deadline = Now.AddDays(10), LastModifiedAt = createdAt });

        Assert.Equal("Proposal (extended)", result.Title);
        Assert.Equal(Now.AddDays(10), result.Deadline);
    }

    [Fact]
    public async Task UpdateMilestoneAsync_ShouldRejectStaleLastModifiedTimestamp()
    {
        await using var context = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(context, Now.AddDays(3));
        var originalCreatedAt = (await context.Milestones.FindAsync(seed.MilestoneId))!.CreatedAt;
        var service = new MilestoneService(context, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        await service.UpdateMilestoneAsync(seed.MilestoneId, new UpdateMilestoneRequest
        {
            Title = "First update",
            Deadline = Now.AddDays(10),
            LastModifiedAt = originalCreatedAt
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateMilestoneAsync(seed.MilestoneId, new UpdateMilestoneRequest
        {
            Title = "Stale update",
            Deadline = Now.AddDays(12),
            LastModifiedAt = originalCreatedAt
        }));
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
    public async Task GetMilestonesAsync_ShouldNotMarkCompletedMilestoneAsOverdue()
    {
        await using var context = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(context, Now.AddDays(-1));
        var milestone = await context.Milestones.FindAsync(seed.MilestoneId);
        milestone!.Status = MilestoneProgressStatus.Completed;
        await context.SaveChangesAsync();
        var service = new MilestoneService(context, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        var result = await service.GetMilestoneByIdAsync(seed.MilestoneId);

        Assert.Equal(MilestoneProgressStatus.Completed, result.Status);
        Assert.False(result.IsOverdue);
    }

    [Fact]
    public async Task GetTopicProgressAsync_ShouldReturnProgressForAllGroupMembers_WhenOneMemberHasOneApprovedMilestone()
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
        Assert.Equal(2, progress.Students.Count);

        // Supervisor sees progress for every member of the approved group.
        var studentA = Assert.Single(progress.Students, student => student.StudentId == seed.StudentId);
        Assert.Equal("Student A", studentA.StudentName);
        Assert.Equal(1, studentA.ApprovedCount);
        Assert.Equal(50.0, studentA.CompletionPercent);
        Assert.Contains(studentA.Milestones, milestone => milestone.Status == "NotSubmitted");

        // Student B belongs to the same group but has not submitted either milestone.
        var studentB = Assert.Single(progress.Students, student => student.StudentId == seed.SecondStudentId);
        Assert.Equal("Student B", studentB.StudentName);
        Assert.Equal(0, studentB.ApprovedCount);
        Assert.Equal(0.0, studentB.CompletionPercent);
        Assert.All(studentB.Milestones, milestone => Assert.Equal("NotSubmitted", milestone.Status));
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
