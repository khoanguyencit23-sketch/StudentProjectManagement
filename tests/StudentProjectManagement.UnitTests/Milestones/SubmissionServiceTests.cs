using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.DTOs.Milestones;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using static StudentProjectManagement.UnitTests.Milestones.MilestoneTestHelpers;

namespace StudentProjectManagement.UnitTests.Milestones;

public sealed class SubmissionServiceTests
{
    private static SubmitMilestoneRequest ValidRequest(Guid milestoneId) => new()
    {
        MilestoneId = milestoneId,
        SubmissionUrl = "https://drive.google.com/file/d/abc/view",
        Note = "First version"
    };

    [Fact]
    public async Task SubmitAsync_ShouldCreatePendingSubmission_WhenBeforeDeadline()
    {
        var anyUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(anyUser);
        var seed = await SeedAsync(context, Now.AddDays(3));

        var service = new SubmissionService(context, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));
        var result = await service.SubmitAsync(ValidRequest(seed.MilestoneId));

        Assert.Equal(SubmissionStatus.Pending, result.Status);
        Assert.Equal(seed.StudentId, result.StudentId);
        Assert.Equal("https://drive.google.com/file/d/abc/view", result.SubmissionUrl);
        Assert.Equal(1, await context.Submissions.CountAsync());
    }

    [Fact]
    public async Task SubmitAsync_ShouldRemainAvailableWhenTasksOrMilestoneAreIncomplete_AndMustNotChangeProgress()
    {
        var anyUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(anyUser);
        var seed = await SeedAsync(context, Now.AddDays(3));
        var task = new ProjectTask
        {
            MilestoneId = seed.MilestoneId,
            Title = "Incomplete work",
            Deadline = Now.AddDays(2),
            Status = StudentProjectManagement.Models.TaskStatus.Uncomplete,
            CompletionPercent = 60,
            Assignees = new List<TaskAssignee>
            {
                new() { StudentId = seed.StudentId, IsMainAssignee = true }
            }
        };
        context.ProjectTasks.Add(task);
        await context.SaveChangesAsync();

        var service = new SubmissionService(context, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));
        var result = await service.SubmitAsync(ValidRequest(seed.MilestoneId));

        Assert.Equal(SubmissionStatus.Pending, result.Status);
        Assert.Equal(StudentProjectManagement.Models.TaskStatus.Uncomplete,
            (await context.ProjectTasks.AsNoTracking().SingleAsync(x => x.Id == task.Id)).Status);
        Assert.Equal(MilestoneProgressStatus.Planned,
            (await context.Milestones.AsNoTracking().SingleAsync(x => x.Id == seed.MilestoneId)).Status);
    }

    [Fact]
    public async Task SubmitAsync_ShouldThrowArgumentException_WhenDeadlineHasPassed()
    {
        var anyUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(anyUser);
        var seed = await SeedAsync(context, Now.AddMinutes(-1));

        var service = new SubmissionService(context, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<ArgumentException>(() => service.SubmitAsync(ValidRequest(seed.MilestoneId)));
        Assert.Equal(0, await context.Submissions.CountAsync());
    }

    [Theory]
    [InlineData("ftp://server/report.docx")]
    [InlineData("C:\\reports\\final.docx")]
    [InlineData("not a url")]
    [InlineData("")]
    public async Task SubmitAsync_ShouldThrowArgumentException_WhenSubmissionIsNotHttpUrl(string url)
    {
        var anyUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(anyUser);
        var seed = await SeedAsync(context, Now.AddDays(3));

        var service = new SubmissionService(context, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));
        var request = ValidRequest(seed.MilestoneId);
        request.SubmissionUrl = url;

        await Assert.ThrowsAsync<ArgumentException>(() => service.SubmitAsync(request));
    }

    [Fact]
    public async Task SubmitAsync_ShouldThrowUnauthorizedAccessException_WhenStudentIsNotApprovedMember()
    {
        var anyUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(anyUser);
        var seed = await SeedAsync(context, Now.AddDays(3), studentApproved: false);

        var service = new SubmissionService(context, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.SubmitAsync(ValidRequest(seed.MilestoneId)));
    }

    [Fact]
    public async Task SubmitAsync_ShouldResetToPending_WhenResubmittingAfterRejection()
    {
        var anyUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(anyUser);
        var seed = await SeedAsync(context, Now.AddDays(3));
        var time = new FixedTimeProvider(Now);

        var studentService = new SubmissionService(context, MockUser(seed.StudentId, "Student"), time);
        var first = await studentService.SubmitAsync(ValidRequest(seed.MilestoneId));

        var lecturerService = new SubmissionService(context, MockUser(seed.SupervisorId, "Lecturer"), time);
        await lecturerService.ReviewSubmissionAsync(first.Id,
            new ReviewSubmissionRequest { Status = SubmissionStatus.Rejected, ReviewNotes = "Missing scope section." });

        var request = ValidRequest(seed.MilestoneId);
        request.SubmissionUrl = "https://github.com/team/repo";
        var second = await studentService.SubmitAsync(request);

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(SubmissionStatus.Pending, second.Status);
        Assert.Null(second.ReviewNotes);
        Assert.Equal("https://github.com/team/repo", second.SubmissionUrl);
        Assert.Equal(1, await context.Submissions.CountAsync());
    }

    [Fact]
    public async Task SubmitAsync_ShouldThrowInvalidOperationException_WhenSubmissionAlreadyApproved()
    {
        var anyUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(anyUser);
        var seed = await SeedAsync(context, Now.AddDays(3));
        var time = new FixedTimeProvider(Now);

        var studentService = new SubmissionService(context, MockUser(seed.StudentId, "Student"), time);
        var first = await studentService.SubmitAsync(ValidRequest(seed.MilestoneId));

        var lecturerService = new SubmissionService(context, MockUser(seed.SupervisorId, "Lecturer"), time);
        await lecturerService.ReviewSubmissionAsync(first.Id, new ReviewSubmissionRequest { Status = SubmissionStatus.Approved });

        await Assert.ThrowsAsync<InvalidOperationException>(() => studentService.SubmitAsync(ValidRequest(seed.MilestoneId)));
    }

    [Fact]
    public async Task GetSubmissionsAsync_ShouldThrowKeyNotFoundException_WhenMilestoneTopicIsMissing()
    {
        await using var context = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(context, Now.AddDays(3));

        // Đánh dấu xóa mềm đề tài.
        // Global Query Filter sẽ không trả về Topic này nữa.
        var topic = await context.Topics.FirstAsync(t => t.Id == seed.TopicId);

        topic.IsDeleted = true;

        await context.SaveChangesAsync();

        var service = new SubmissionService(context, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.GetSubmissionsAsync(seed.MilestoneId));
    }

    [Fact]
    public async Task ReviewSubmissionAsync_ShouldApprove_WhenCalledBySupervisor()
    {
        var anyUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(anyUser);
        var seed = await SeedAsync(context, Now.AddDays(3));
        var time = new FixedTimeProvider(Now);

        var studentService = new SubmissionService(context, MockUser(seed.StudentId, "Student"), time);
        var submission = await studentService.SubmitAsync(ValidRequest(seed.MilestoneId));

        var lecturerService = new SubmissionService(context, MockUser(seed.SupervisorId, "Lecturer"), time);
        var reviewed = await lecturerService.ReviewSubmissionAsync(submission.Id,
            new ReviewSubmissionRequest { Status = SubmissionStatus.Approved, ReviewNotes = "Good." });

        Assert.Equal(SubmissionStatus.Approved, reviewed.Status);
        Assert.Equal(seed.SupervisorId, reviewed.ReviewedBy);
        Assert.Equal(Now, reviewed.ReviewedAt);
    }

    [Fact]
    public async Task ReviewSubmissionAsync_ShouldThrowUnauthorizedAccessException_WhenLecturerIsNotSupervisor()
    {
        var anyUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(anyUser);
        var seed = await SeedAsync(context, Now.AddDays(3));
        var time = new FixedTimeProvider(Now);

        var studentService = new SubmissionService(context, MockUser(seed.StudentId, "Student"), time);
        var submission = await studentService.SubmitAsync(ValidRequest(seed.MilestoneId));

        var otherLecturer = new SubmissionService(context, MockUser(Guid.NewGuid(), "Lecturer"), time);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => otherLecturer.ReviewSubmissionAsync(
            submission.Id, new ReviewSubmissionRequest { Status = SubmissionStatus.Approved }));
    }

    [Fact]
    public async Task ReviewSubmissionAsync_ShouldThrowArgumentException_WhenRejectingWithoutNotes()
    {
        var anyUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(anyUser);
        var seed = await SeedAsync(context, Now.AddDays(3));
        var time = new FixedTimeProvider(Now);

        var studentService = new SubmissionService(context, MockUser(seed.StudentId, "Student"), time);
        var submission = await studentService.SubmitAsync(ValidRequest(seed.MilestoneId));

        var lecturerService = new SubmissionService(context, MockUser(seed.SupervisorId, "Lecturer"), time);

        await Assert.ThrowsAsync<ArgumentException>(() => lecturerService.ReviewSubmissionAsync(
            submission.Id, new ReviewSubmissionRequest { Status = SubmissionStatus.Rejected }));
    }

    [Fact]
    public async Task ReviewSubmissionAsync_ShouldThrowArgumentException_WhenStatusIsPending()
    {
        var anyUser = MockUser(Guid.NewGuid(), "Admin");
        await using var context = CreateDbContext(anyUser);
        var seed = await SeedAsync(context, Now.AddDays(3));
        var time = new FixedTimeProvider(Now);

        var studentService = new SubmissionService(context, MockUser(seed.StudentId, "Student"), time);
        var submission = await studentService.SubmitAsync(ValidRequest(seed.MilestoneId));

        var lecturerService = new SubmissionService(context, MockUser(seed.SupervisorId, "Lecturer"), time);

        await Assert.ThrowsAsync<ArgumentException>(() => lecturerService.ReviewSubmissionAsync(
            submission.Id, new ReviewSubmissionRequest { Status = SubmissionStatus.Pending }));
    }
}
