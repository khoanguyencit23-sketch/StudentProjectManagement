using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Data;
using StudentProjectManagement.DTOs.Progress;
using StudentProjectManagement.Models;
using StudentProjectManagement.Services;
using ProgressTaskStatus = StudentProjectManagement.Models.TaskStatus;
using static StudentProjectManagement.UnitTests.Milestones.MilestoneTestHelpers;

namespace StudentProjectManagement.UnitTests.Milestones;

public sealed class ProgressServiceBusinessRuleTests
{
    private static async Task<ProjectTask> AddTaskAsync(
        ApplicationDbContext context,
        Seed seed,
        ProgressTaskStatus status = ProgressTaskStatus.ToDo,
        decimal completionPercent = 0,
        bool assignSeedStudent = true)
    {
        var task = new ProjectTask
        {
            MilestoneId = seed.MilestoneId,
            Title = "Implement project feature",
            Description = "Implement and test the assigned feature.",
            Deadline = Now.AddDays(5),
            Status = status,
            CompletionPercent = completionPercent,
            RowVersion = new byte[] { 1, 2, 3 }
        };

        if (assignSeedStudent)
        {
            task.Assignees.Add(new TaskAssignee
            {
                StudentId = seed.StudentId,
                IsMainAssignee = true
            });
        }

        context.ProjectTasks.Add(task);
        await context.SaveChangesAsync();
        return task;
    }

    private static CreateTaskRequest ValidCreateRequest(Guid studentId) => new()
    {
        Title = "Implement project feature",
        Description = "Implement and test the assigned feature.",
        Deadline = Now.AddDays(5),
        Assignees = new List<TaskAssigneeRequest>
        {
            new() { StudentId = studentId, IsMainAssignee = true }
        }
    };

    private static UpdateTaskProgressRequest ProgressRequest(
        ProjectTask task,
        ProgressTaskStatus status = ProgressTaskStatus.InProgress,
        decimal completionPercent = 50,
        string? blockedReason = null,
        byte[]? rowVersion = null) => new()
    {
        Status = status,
        CompletionPercent = completionPercent,
        BlockedReason = blockedReason,
        RowVersion = Convert.ToBase64String(rowVersion ?? task.RowVersion)
    };

    [Fact]
    public async Task CreateTaskAsync_ShouldSucceed_WhenAssigneeIsApprovedTopicMember()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        var result = await service.CreateTaskAsync(seed.MilestoneId, ValidCreateRequest(seed.StudentId), CancellationToken.None);

        Assert.Equal("Implement project feature", result.Title);
        Assert.Single(result.Assignees);
        Assert.Equal(seed.StudentId, result.Assignees[0].StudentId);
        Assert.True(result.Assignees[0].IsMainAssignee);

        var history = await db.ProgressHistories.SingleAsync(x => x.TaskId == result.Id);
        Assert.Equal(seed.SupervisorId, history.ActorId);
        Assert.Equal("TaskCreated", history.Action);
    }

    [Fact]
    public async Task CreateTaskAsync_ShouldRejectAssigneeWhoIsNotAnApprovedTopicMember()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var unapprovedStudentId = Guid.NewGuid();
        db.Users.Add(new User
        {
            Id = unapprovedStudentId,
            FullName = "Unapproved Student",
            Email = "unapproved@example.test"
        });
        await db.SaveChangesAsync();

        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));
        var request = ValidCreateRequest(unapprovedStudentId);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateTaskAsync(seed.MilestoneId, request, CancellationToken.None));

        Assert.Empty(await db.ProjectTasks.ToListAsync());
        Assert.Empty(await db.ProgressHistories.ToListAsync());
    }

    [Fact]
    public async Task CreateTaskAsync_ShouldRejectWhenNoPrimaryAssigneeIsSelected()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));
        var request = ValidCreateRequest(seed.StudentId);
        request.Assignees[0].IsMainAssignee = false;

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateTaskAsync(seed.MilestoneId, request, CancellationToken.None));

        Assert.Empty(await db.ProjectTasks.ToListAsync());
    }

    [Fact]
    public async Task UpdateProgressAsync_ShouldRejectCompletionPercentOutsideRange()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.UpdateProgressAsync(task.Id, ProgressRequest(task, completionPercent: 101), CancellationToken.None));

        var unchanged = await db.ProjectTasks.AsNoTracking().SingleAsync(x => x.Id == task.Id);
        Assert.Equal(0m, unchanged.CompletionPercent);
    }

    [Fact]
    public async Task UpdateProgressAsync_ShouldAllowAssignedStudentToMarkTaskCompletedAtOneHundredPercent()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        var result = await service.UpdateProgressAsync(
            task.Id,
            ProgressRequest(task, status: ProgressTaskStatus.Completed, completionPercent: 100),
            CancellationToken.None);

        Assert.Equal(ProgressTaskStatus.Completed, result.Status);
        Assert.Equal(100m, result.CompletionPercent);
        Assert.Contains(await db.ProgressHistories.ToListAsync(), x => x.Action == "TaskCompletedByAssignee");
    }

    [Fact]
    public async Task UpdateProgressAsync_ShouldRejectCompletedStatusBelowOneHundredPercent()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.UpdateProgressAsync(
                task.Id,
                ProgressRequest(task, status: ProgressTaskStatus.Completed, completionPercent: 99),
                CancellationToken.None));

        var unchanged = await db.ProjectTasks.AsNoTracking().SingleAsync(x => x.Id == task.Id);
        Assert.Equal(ProgressTaskStatus.ToDo, unchanged.Status);
    }

    [Fact]
    public async Task UpdateProgressAsync_ShouldRequireReasonWhenTaskIsBlocked()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.UpdateProgressAsync(
                task.Id,
                ProgressRequest(task, status: ProgressTaskStatus.Blocked, completionPercent: 20),
                CancellationToken.None));
    }

    [Fact]
    public async Task UpdateProgressAsync_ShouldNotAllowAssignedStudentToReopenBlockedTask()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, status: ProgressTaskStatus.Blocked);
        task.BlockedReason = "Waiting for API access";
        await db.SaveChangesAsync();
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.UpdateProgressAsync(task.Id,
                ProgressRequest(task, status: ProgressTaskStatus.InProgress, completionPercent: 30),
                CancellationToken.None));

        var persisted = await db.ProjectTasks.AsNoTracking().SingleAsync(x => x.Id == task.Id);
        Assert.Equal(ProgressTaskStatus.Blocked, persisted.Status);
        Assert.Equal("Waiting for API access", persisted.BlockedReason);
    }

    [Fact]
    public async Task UnblockTaskAsync_ShouldAllowSupervisorAndRecordHistory()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, status: ProgressTaskStatus.Blocked);
        task.BlockedReason = "Waiting for API access";
        await db.SaveChangesAsync();
        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        var result = await service.UnblockTaskAsync(task.Id, CancellationToken.None);

        Assert.Equal(ProgressTaskStatus.InProgress, result.Status);
        Assert.Null(result.BlockedReason);
        Assert.Contains(await db.ProgressHistories.ToListAsync(), x => x.Action == "TaskUnblocked");
    }

    [Fact]
    public async Task MarkTaskUncompleteAsync_ShouldSubtractFromCompletionScoreAndKeepHistoryWhenRestored()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, status: ProgressTaskStatus.Completed, completionPercent: 100);
        var supervisor = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        var uncomplete = await supervisor.MarkTaskUncompleteAsync(
            task.Id,
            new MarkTaskUncompleteRequest { Reason = "Evidence did not meet the required quality." },
            CancellationToken.None);
        Assert.Equal(ProgressTaskStatus.Uncomplete, uncomplete.Status);
        Assert.Equal("Evidence did not meet the required quality.", uncomplete.UncompleteReason);

        var progressAfterUncomplete = await supervisor.GetProgressAsync(seed.TopicId, CancellationToken.None);
        Assert.Equal(1, progressAfterUncomplete.UncompleteTaskCount);
        Assert.Equal(99m, progressAfterUncomplete.GroupCompletionScore);

        var student = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));
        var restored = await student.UpdateProgressAsync(
            task.Id,
            ProgressRequest(task, status: ProgressTaskStatus.Completed, completionPercent: 100,
                rowVersion: Convert.FromBase64String(uncomplete.RowVersion)),
            CancellationToken.None);

        Assert.Equal(ProgressTaskStatus.Completed, restored.Status);
        Assert.Null(restored.UncompleteReason);
        var finalProgress = await supervisor.GetProgressAsync(seed.TopicId, CancellationToken.None);
        Assert.Equal(0, finalProgress.UncompleteTaskCount);
        Assert.Equal(100m, finalProgress.GroupCompletionScore);
        Assert.Contains(await db.ProgressHistories.ToListAsync(), x => x.Action == "TaskMarkedUncomplete");
        Assert.Contains(await db.ProgressHistories.ToListAsync(), x => x.Action == "TaskCompletedByAssignee");
    }

    [Fact]
    public async Task MarkTaskUncompleteAsync_ShouldRequireAReason()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, status: ProgressTaskStatus.Completed, completionPercent: 100);
        var supervisor = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            supervisor.MarkTaskUncompleteAsync(
                task.Id,
                new MarkTaskUncompleteRequest { Reason = " " },
                CancellationToken.None));
    }

    [Fact]
    public async Task GetProgressAsync_ShouldUseConfiguredTaskWeights()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var first = await AddTaskAsync(db, seed, completionPercent: 50);
        first.Weight = 1m;
        var second = await AddTaskAsync(db, seed, completionPercent: 100);
        second.Weight = 3m;
        await db.SaveChangesAsync();
        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        var result = await service.GetProgressAsync(seed.TopicId, CancellationToken.None);

        Assert.Equal(87.5m, result.CompletionPercent);
        Assert.Equal(87.5m, Assert.Single(result.Milestones).CompletionPercent);
    }

    [Fact]
    public async Task UpdateProgressAsync_ShouldRejectMissingRowVersion()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));
        var request = ProgressRequest(task);
        request.RowVersion = "";

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.UpdateProgressAsync(task.Id, request, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateProgressAsync_ShouldRejectMalformedRowVersion()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));
        var request = ProgressRequest(task);
        request.RowVersion = "not-base64";

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.UpdateProgressAsync(task.Id, request, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateProgressAsync_ShouldRejectStudentWhoIsNotAssignedToTask()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed);
        var otherStudentId = Guid.NewGuid();
        db.Users.Add(new User
        {
            Id = otherStudentId,
            FullName = "Other Student",
            Email = "other@example.test"
        });
        await db.SaveChangesAsync();

        var service = new ProgressService(db, MockUser(otherStudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.UpdateProgressAsync(task.Id, ProgressRequest(task), CancellationToken.None));
    }

    [Fact]
    public async Task SubmitForReviewAsync_ShouldRejectTaskBelowOneHundredPercent()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.InProgress, 99);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SubmitForReviewAsync(task.Id, CancellationToken.None));
    }

    [Fact]
    public async Task SubmitForReviewAsync_ShouldMoveFullyCompletedWorkToReviewQueue()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.InProgress, 100);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        var result = await service.SubmitForReviewAsync(task.Id, CancellationToken.None);

        Assert.Equal(ProgressTaskStatus.SubmittedForReview, result.Status);
        Assert.Equal("SubmittedForReview", await db.ProgressHistories
            .Where(x => x.TaskId == task.Id)
            .Select(x => x.Action)
            .SingleAsync());
    }

    [Fact]
    public async Task SubmitForReviewAsync_ShouldRejectDuplicateSubmission()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.SubmittedForReview, 100);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SubmitForReviewAsync(task.Id, CancellationToken.None));
    }

    [Fact]
    public async Task SubmitForReviewAsync_ShouldRejectTaskWithInvalidCompletionAboveOneHundred()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.InProgress, 101);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SubmitForReviewAsync(task.Id, CancellationToken.None));
    }

    [Fact]
    public async Task ReviewTaskAsync_ShouldRejectTaskThatWasNotSubmittedForReview()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.InProgress, 100);
        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ReviewTaskAsync(task.Id, new ReviewTaskRequest { Approve = true }, CancellationToken.None));

        var unchanged = await db.ProjectTasks.AsNoTracking().SingleAsync(x => x.Id == task.Id);
        Assert.Equal(ProgressTaskStatus.InProgress, unchanged.Status);
    }

    [Fact]
    public async Task ReviewTaskAsync_ShouldRequireCommentWhenRequestingRevision()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.SubmittedForReview, 100);
        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.ReviewTaskAsync(task.Id, new ReviewTaskRequest
            {
                Approve = false,
                Comment = "   "
            }, CancellationToken.None));
    }

    [Fact]
    public async Task ReviewTaskAsync_ShouldCompleteSubmittedTask_WhenSupervisorApproves()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.SubmittedForReview, 100);
        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        var result = await service.ReviewTaskAsync(task.Id, new ReviewTaskRequest
        {
            Approve = true,
            Comment = "Accepted."
        }, CancellationToken.None);

        Assert.Equal(ProgressTaskStatus.Completed, result.Status);
        Assert.Equal(100m, result.CompletionPercent);
        Assert.Equal("TaskCompleted", await db.ProgressHistories
            .Where(x => x.TaskId == task.Id)
            .Select(x => x.Action)
            .SingleAsync());
    }

    [Fact]
    public async Task ConfirmMilestoneAsync_ShouldRequireAtLeastOneTaskAndAllTasksCompleted()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ConfirmMilestoneAsync(seed.MilestoneId, CancellationToken.None));

        await AddTaskAsync(db, seed, ProgressTaskStatus.InProgress, 100);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ConfirmMilestoneAsync(seed.MilestoneId, CancellationToken.None));

        var task = await db.ProjectTasks.SingleAsync(x => x.MilestoneId == seed.MilestoneId);
        task.Status = ProgressTaskStatus.Completed;
        await db.SaveChangesAsync();

        await service.ConfirmMilestoneAsync(seed.MilestoneId, CancellationToken.None);

        var completedMilestone = await db.Milestones.AsNoTracking().SingleAsync(x => x.Id == seed.MilestoneId);
        Assert.Equal(MilestoneProgressStatus.Completed, completedMilestone.Status);
    }

    [Fact]
    public async Task GetProgressAsync_ShouldDenyUserWhoIsNotApprovedProjectMember()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var outsideStudentId = Guid.NewGuid();
        db.Users.Add(new User
        {
            Id = outsideStudentId,
            FullName = "Outside Student",
            Email = "outside@example.test"
        });
        await db.SaveChangesAsync();

        var service = new ProgressService(db, MockUser(outsideStudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.GetProgressAsync(seed.TopicId, CancellationToken.None));
    }

    [Fact]
    public async Task AddFeedbackReplyAsync_ShouldDenyUserWhoIsNotAnApprovedProjectMember()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed);
        var outsideStudentId = Guid.NewGuid();
        db.Users.Add(new User
        {
            Id = outsideStudentId,
            FullName = "Outside Student",
            Email = "outside@example.test"
        });
        await db.SaveChangesAsync();

        var service = new ProgressService(db, MockUser(outsideStudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.AddFeedbackReplyAsync(task.Id, new CreateFeedbackRequest
            {
                Content = "I have a question."
            }, CancellationToken.None));

        Assert.Empty(await db.TaskFeedbacks.ToListAsync());
    }
}
