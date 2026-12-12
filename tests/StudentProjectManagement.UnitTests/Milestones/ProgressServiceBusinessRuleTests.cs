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
        bool assignSeedStudent = true,
        DateTimeOffset? deadline = null)
    {
        var task = new ProjectTask
        {
            MilestoneId = seed.MilestoneId,
            Title = "Implement project feature",
            Description = "Implement and test the assigned feature.",
            Deadline = deadline ?? Now.AddDays(5),
            Status = status,
            CompletionPercent = completionPercent,
            RowVersion = new byte[] { 1, 2, 3 }
        };
        if (assignSeedStudent)
            task.Assignees.Add(new TaskAssignee { StudentId = seed.StudentId, IsMainAssignee = true });
        context.ProjectTasks.Add(task);
        await context.SaveChangesAsync();
        return task;
    }

    private static CreateTaskRequest ValidCreateRequest() => new()
    {
        Title = "Implement project feature",
        Description = "Implement and test the assigned feature.",
        Deadline = Now.AddDays(5)
    };

    private static string Version(ProjectTask task) => Convert.ToBase64String(task.RowVersion);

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
    public async Task CreateTaskAsync_ShouldCreateTaskWithoutAssignee()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        var result = await service.CreateTaskAsync(seed.MilestoneId, ValidCreateRequest(), CancellationToken.None);

        Assert.Equal("Implement project feature", result.Title);
        Assert.True(result.IsUnassigned);
        Assert.Empty(result.Assignees);
        Assert.Equal(ProgressTaskStatus.ToDo, result.Status);
        var history = await db.ProgressHistories.SingleAsync(x => x.TaskId == result.Id);
        Assert.Equal(seed.StudentId, history.ActorId);
        Assert.Equal("TaskCreated", history.Action);
    }

    [Fact]
    public async Task GetTasksAsync_ShouldReturnTasksOnlyForAnApprovedProjectMember()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, assignSeedStudent: false);
        var studentService = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        var result = await studentService.GetTasksAsync(seed.MilestoneId, CancellationToken.None);

        Assert.Collection(result, returned => Assert.Equal(task.Id, returned.Id));
        var outsider = new ProgressService(db, MockUser(Guid.NewGuid(), "Student"), new FixedTimeProvider(Now));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => outsider.GetTasksAsync(seed.MilestoneId, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateTaskAsync_ShouldUpdateTaskAndKeepChangeHistory()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, assignSeedStudent: false);
        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        var result = await service.UpdateTaskAsync(task.Id, new UpdateTaskRequest
        {
            Title = "Updated feature",
            Description = "Updated requirements",
            Deadline = Now.AddDays(8),
            RowVersion = Version(task)
        }, CancellationToken.None);

        Assert.Equal("Updated feature", result.Title);
        Assert.Contains(await db.ProgressHistories.Where(x => x.TaskId == task.Id).Select(x => x.Action).ToListAsync(), x => x == "TaskUpdated");
    }

    [Fact]
    public async Task CreateTaskAsync_ShouldRejectPastDeadline()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));
        var request = ValidCreateRequest();
        request.Deadline = Now.AddMinutes(-1);

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateTaskAsync(seed.MilestoneId, request, CancellationToken.None));
        Assert.Empty(await db.ProjectTasks.ToListAsync());
    }

    [Fact]
    public async Task SelectTaskAsync_ShouldAllowApprovedMemberToSelectUnassignedTask()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, assignSeedStudent: false);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        var result = await service.SelectTaskAsync(task.Id, new SelectTaskRequest { RowVersion = Version(task) }, CancellationToken.None);

        Assert.Equal(ProgressTaskStatus.InProgress, result.Status);
        var assignee = Assert.Single(result.Assignees);
        Assert.Equal(seed.StudentId, assignee.StudentId);
        Assert.Equal("TaskSelected", await db.ProgressHistories.Where(x => x.TaskId == task.Id).Select(x => x.Action).SingleAsync());
    }

    [Fact]
    public async Task SelectTaskAsync_ShouldMoveMilestoneToInProgressWhenFirstTaskIsSelected()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, assignSeedStudent: false);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await service.SelectTaskAsync(task.Id, new SelectTaskRequest { RowVersion = Version(task) }, CancellationToken.None);

        var milestone = await db.Milestones.AsNoTracking().SingleAsync(x => x.Id == seed.MilestoneId);
        Assert.Equal(MilestoneProgressStatus.InProgress, milestone.Status);
    }

    [Fact]
    public async Task SelectTaskAsync_ShouldRejectTaskAlreadyAssignedToAnotherMember()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SelectTaskAsync(task.Id, new SelectTaskRequest { RowVersion = Version(task) }, CancellationToken.None));
    }

    [Fact]
    public async Task SelectTaskAsync_ShouldRejectStudentNotApprovedForTopic()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, assignSeedStudent: false);
        var outsider = Guid.NewGuid();
        db.Users.Add(new User { Id = outsider, FullName = "Outsider", Email = "outsider@spm.local" });
        await db.SaveChangesAsync();
        var service = new ProgressService(db, MockUser(outsider, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.SelectTaskAsync(task.Id, new SelectTaskRequest { RowVersion = Version(task) }, CancellationToken.None));
    }

    [Fact]
    public async Task ReassignTaskAsync_ShouldPersistNewSingleAssigneeAndHistory()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed);
        var secondStudentId = seed.SecondStudentId;
        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        var result = await service.ReassignTaskAsync(task.Id, new ReassignTaskRequest
        {
            StudentId = secondStudentId,
            RowVersion = Version(task)
        }, CancellationToken.None);

        var assignee = Assert.Single(result.Assignees);
        Assert.Equal(secondStudentId, assignee.StudentId);
        Assert.Equal(secondStudentId, await db.TaskAssignees.Where(x => x.TaskId == task.Id).Select(x => x.StudentId).SingleAsync());
        var historyActions = await db.ProgressHistories
            .Where(x => x.TaskId == task.Id)
            .Select(x => x.Action)
            .ToListAsync();
        Assert.Contains("TaskReassigned", historyActions);
        Assert.Contains("TaskStatusChanged", historyActions);
    }

    [Fact]
    public async Task ReassignTaskAsync_ShouldRequireCompletedTaskToBeMarkedUncompleteFirst()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.Completed, 100);
        var secondStudentId = seed.SecondStudentId;
        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ReassignTaskAsync(task.Id,
            new ReassignTaskRequest { StudentId = secondStudentId, RowVersion = Version(task) }, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateProgressAsync_ShouldRejectCompletionPercentOutsideRange()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateProgressAsync(task.Id, ProgressRequest(task, completionPercent: 101), CancellationToken.None));
        Assert.Equal(0m, (await db.ProjectTasks.AsNoTracking().SingleAsync(x => x.Id == task.Id)).CompletionPercent);
    }

    [Theory]
    [InlineData(ProgressTaskStatus.Completed)]
    [InlineData(ProgressTaskStatus.Uncomplete)]
    [InlineData(ProgressTaskStatus.ToDo)]
    public async Task UpdateProgressAsync_ShouldNotAllowMemberToSetSupervisorOrCompletionOnlyStates(ProgressTaskStatus status)
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateProgressAsync(task.Id, ProgressRequest(task, status, 100), CancellationToken.None));
        Assert.Equal(ProgressTaskStatus.ToDo, (await db.ProjectTasks.AsNoTracking().SingleAsync(x => x.Id == task.Id)).Status);
    }

    [Fact]
    public async Task UpdateProgressAsync_ShouldRequireReasonWhenTaskIsBlocked()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateProgressAsync(task.Id, ProgressRequest(task, ProgressTaskStatus.Blocked, 20), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateProgressAsync_ShouldNotAllowStudentToUnblockTaskWithoutSupervisorApproval()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.Blocked, 25);
        task.BlockedReason = "Waiting for supervisor decision.";
        await db.SaveChangesAsync();
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateProgressAsync(
            task.Id, ProgressRequest(task, ProgressTaskStatus.InProgress, 30), CancellationToken.None));
    }

    [Fact]
    public async Task UnblockTaskAsync_ShouldRequireSupervisorAndKeepHistory()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.Blocked, 25);
        task.BlockedReason = "Waiting for clarification.";
        await db.SaveChangesAsync();
        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        var result = await service.UnblockTaskAsync(task.Id,
            new UnblockTaskRequest { RowVersion = Version(task) }, CancellationToken.None);

        Assert.Equal(ProgressTaskStatus.InProgress, result.Status);
        Assert.Null(result.BlockedReason);
        Assert.Equal("TaskUnblocked", await db.ProgressHistories.Where(x => x.TaskId == task.Id).Select(x => x.Action).SingleAsync());
    }

    [Fact]
    public async Task AddFeedbackReplyAsync_ShouldAllowAssignedMemberToReplyAfterSupervisorFeedback()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.InProgress, 25);
        var supervisorService = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));
        var studentService = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await supervisorService.AddFeedbackAsync(task.Id, new CreateFeedbackRequest { Content = "Please clarify the acceptance criteria." }, CancellationToken.None);
        var reply = await studentService.AddFeedbackReplyAsync(task.Id, new CreateFeedbackRequest { Content = "I have updated the acceptance criteria." }, CancellationToken.None);

        Assert.Equal(seed.StudentId, reply.AuthorId);
        Assert.Equal("I have updated the acceptance criteria.", reply.Content);
        Assert.Contains(await db.ProgressHistories.Where(x => x.TaskId == task.Id).Select(x => x.Action).ToListAsync(), x => x == "FeedbackReplied");
    }

    [Fact]
    public async Task GetHistoryAsync_ShouldReturnTaskHistoryWithActorName()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        var created = await service.CreateTaskAsync(seed.MilestoneId, ValidCreateRequest(), CancellationToken.None);
        var history = await service.GetHistoryAsync(seed.TopicId, CancellationToken.None);

        var taskHistory = Assert.Single(history, x => x.TaskId == created.Id);
        Assert.Equal(seed.StudentId, taskHistory.ActorId);
        Assert.Equal("Student A", taskHistory.ActorName);
        Assert.Equal("TaskCreated", taskHistory.Action);
        Assert.Null(taskHistory.MilestoneId);
    }

    [Fact]
    public async Task AddFeedbackReplyAsync_ShouldRequireSupervisorFeedbackFirst()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.InProgress, 25);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AddFeedbackReplyAsync(task.Id,
            new CreateFeedbackRequest { Content = "I have completed the requested changes." }, CancellationToken.None));
    }

    [Fact]
    public async Task CompleteTaskAsync_ShouldLetAssignedMemberMarkCompletedWithoutSupervisorReview()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.InProgress, 75);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        var result = await service.CompleteTaskAsync(task.Id, new TaskCompletionRequest { RowVersion = Version(task) }, CancellationToken.None);

        Assert.Equal(ProgressTaskStatus.Completed, result.Status);
        Assert.Equal(100m, result.CompletionPercent);
        Assert.Equal("TaskCompleted", await db.ProgressHistories.Where(x => x.TaskId == task.Id).Select(x => x.Action).SingleAsync());
    }

    [Fact]
    public async Task UpdateProgressAsync_ShouldNotAllowAssigneeToReopenCompletedTask()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.Completed, 100);
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateProgressAsync(
            task.Id, ProgressRequest(task, ProgressTaskStatus.InProgress, 80), CancellationToken.None));
        Assert.Equal(ProgressTaskStatus.Completed,
            (await db.ProjectTasks.AsNoTracking().SingleAsync(x => x.Id == task.Id)).Status);
    }

    [Fact]
    public async Task CompleteTaskAsync_ShouldNotAllowMemberToCompleteBlockedTaskBeforeSupervisorUnblocksIt()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.Blocked, 70);
        task.BlockedReason = "Waiting for supervisor decision.";
        await db.SaveChangesAsync();
        var service = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CompleteTaskAsync(
            task.Id, new TaskCompletionRequest { RowVersion = Version(task) }, CancellationToken.None));
    }

    [Fact]
    public async Task MarkTaskUncompleteAsync_ShouldRequireSupervisorAndReason()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.Completed, 100);
        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        var result = await service.MarkTaskUncompleteAsync(task.Id,
            new UncompleteTaskRequest { Reason = "The submitted work does not meet the acceptance criteria.", RowVersion = Version(task) }, CancellationToken.None);

        Assert.Equal(ProgressTaskStatus.Uncomplete, result.Status);
        Assert.Equal("The submitted work does not meet the acceptance criteria.", result.UncompleteReason);
        Assert.Equal("TaskUncomplete", await db.ProgressHistories.Where(x => x.TaskId == task.Id).Select(x => x.Action).SingleAsync());
    }

    [Fact]
    public async Task CompleteTaskAsync_ShouldRecoverUncompleteTaskAndRestoreGroupCompletionScore()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.Uncomplete, 60);
        task.UncompleteReason = "Needs correction.";
        await db.SaveChangesAsync();
        var studentService = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        var before = await studentService.GetProgressAsync(seed.TopicId, CancellationToken.None);
        Assert.Equal(99, before.GroupCompletionScore);

        var recovered = await studentService.CompleteTaskAsync(task.Id, new TaskCompletionRequest { RowVersion = Version(task) }, CancellationToken.None);
        Assert.Equal(ProgressTaskStatus.Completed, recovered.Status);
        Assert.Null(recovered.UncompleteReason);

        var after = await studentService.GetProgressAsync(seed.TopicId, CancellationToken.None);
        Assert.Equal(100, after.GroupCompletionScore);
        Assert.Equal(0, after.UncompleteTasks);
    }

    [Fact]
    public async Task RefreshMilestone_ShouldNotAutoCompleteWhenAllTasksBecomeCompleted()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.InProgress, 50);
        var studentService = new ProgressService(db, MockUser(seed.StudentId, "Student"), new FixedTimeProvider(Now));

        await studentService.CompleteTaskAsync(task.Id, new TaskCompletionRequest { RowVersion = Version(task) }, CancellationToken.None);
        var milestone = await db.Milestones.AsNoTracking().SingleAsync(x => x.Id == seed.MilestoneId);
        Assert.NotEqual(MilestoneProgressStatus.Completed, milestone.Status);
    }

    [Fact]
    public async Task ConfirmMilestoneAsync_ShouldRequireAllTasksCompletedAndSupervisorConfirmation()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ConfirmMilestoneAsync(seed.MilestoneId, CancellationToken.None));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.Completed, 100);
        await service.ConfirmMilestoneAsync(seed.MilestoneId, CancellationToken.None);

        Assert.Equal(MilestoneProgressStatus.Completed, (await db.Milestones.AsNoTracking().SingleAsync(x => x.Id == seed.MilestoneId)).Status);
        var milestoneHistory = await db.ProgressHistories.SingleAsync(x => x.MilestoneId == seed.MilestoneId && x.Action == "MilestoneCompleted");
        Assert.Equal(MilestoneProgressStatus.Planned.ToString(), milestoneHistory.PreviousValue);
        Assert.Equal(MilestoneProgressStatus.Completed.ToString(), milestoneHistory.NewValue);
    }

    [Fact]
    public async Task GetProgressAsync_ShouldShowAllTasksToEveryApprovedMemberAndKeepOverdueAsWarning()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.InProgress, 40, deadline: Now.AddDays(-1));
        var secondStudentId = seed.SecondStudentId;
        var service = new ProgressService(db, MockUser(secondStudentId, "Student"), new FixedTimeProvider(Now));

        var result = await service.GetProgressAsync(seed.TopicId, CancellationToken.None);
        var returnedTask = Assert.Single(result.Milestones.Single().Tasks);
        Assert.Equal(task.Id, returnedTask.Id);
        Assert.Equal(ProgressTaskStatus.InProgress, returnedTask.Status);
        Assert.True(returnedTask.IsOverdue);
        Assert.Equal(1, result.OverdueTasks);
        var ownProgress = Assert.Single(result.Members);
        Assert.Equal(secondStudentId, ownProgress.StudentId);
    }

    [Fact]
    public async Task GetProgressAsync_ShouldExposeAllIndividualMemberStatsOnlyToSupervisor()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        var result = await service.GetProgressAsync(seed.TopicId, CancellationToken.None);

        Assert.Equal(2, result.Members.Count);
    }

    [Fact]
    public async Task GetContributionsAsync_ShouldUseEqualBaseShareAndNotInventPenalty()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var secondStudentId = seed.SecondStudentId;
        var task = await AddTaskAsync(db, seed, ProgressTaskStatus.Uncomplete);
        task.UncompleteReason = "Needs work.";
        await db.SaveChangesAsync();
        var service = new ProgressService(db, MockUser(seed.SupervisorId, "Lecturer"), new FixedTimeProvider(Now));

        var contributions = await service.GetContributionsAsync(seed.TopicId, ownOnly: false, CancellationToken.None);
        Assert.Equal(2, contributions.Count);
        Assert.All(contributions, x => Assert.Equal(50m, x.BaseContributionPercent));
        Assert.True(contributions.Single(x => x.StudentId == seed.StudentId).IndividualPenaltyPendingConfiguration);
        Assert.False(contributions.Single(x => x.StudentId == secondStudentId).IndividualPenaltyPendingConfiguration);
    }

    [Fact]
    public async Task GetProgressAsync_ShouldDenyUserWhoIsNotApprovedProjectMember()
    {
        await using var db = CreateDbContext(MockUser(Guid.NewGuid(), "Admin"));
        var seed = await SeedAsync(db, Now.AddDays(3));
        var outsideStudentId = Guid.NewGuid();
        db.Users.Add(new User { Id = outsideStudentId, FullName = "Outside Student", Email = "outside@example.test" });
        await db.SaveChangesAsync();
        var service = new ProgressService(db, MockUser(outsideStudentId, "Student"), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetProgressAsync(seed.TopicId, CancellationToken.None));
    }
}
