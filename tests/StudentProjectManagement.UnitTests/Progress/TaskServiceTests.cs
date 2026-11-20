using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Application.Progress.DTOs;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.UnitTests.Progress;

public sealed class TaskServiceTests
{
    // ---------- BR-PRO-05 / BR-PRO-06: tạo và phân công ----------

    [Fact]
    public async Task CreateTask_ShouldSucceed_WithMultipleAssignees()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();

        var task = await f.NewTaskAsync(milestone.Id, includeLeader: true);

        Assert.Equal(ProjectTaskStatus.ToDo, task.Status);
        Assert.Equal(0, task.ProgressPercent);
        Assert.Equal(2, task.Assignees.Count);
        Assert.Single(task.Assignees, a => a.IsPrimary);
    }

    [Fact]
    public async Task CreateTask_ShouldThrowArgumentException_WhenAssigneeIsNotInGroup()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            f.Tasks(f.SupervisorId, "Lecturer").CreateTaskAsync(milestone.Id, new CreateTaskRequest
            {
                Title = "T",
                Description = "D",
                Deadline = ProgressFixture.Start.AddDays(3),
                Assignees = new List<TaskAssigneeRequest> { new() { StudentId = f.OutsiderId, IsPrimary = true } }
            }));
    }

    [Fact]
    public async Task CreateTask_ShouldThrowArgumentException_WhenNoPrimaryAssignee()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            f.Tasks(f.SupervisorId, "Lecturer").CreateTaskAsync(milestone.Id, new CreateTaskRequest
            {
                Title = "T",
                Description = "D",
                Deadline = ProgressFixture.Start.AddDays(3),
                Assignees = new List<TaskAssigneeRequest> { new() { StudentId = f.MemberId, IsPrimary = false } }
            }));
    }

    [Fact]
    public async Task CreateTask_ShouldThrowUnauthorized_WhenCalledByGroupLeader()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            f.Tasks(f.LeaderId, "Student").CreateTaskAsync(milestone.Id, new CreateTaskRequest
            {
                Title = "T",
                Description = "D",
                Deadline = ProgressFixture.Start.AddDays(3),
                Assignees = new List<TaskAssigneeRequest> { new() { StudentId = f.MemberId, IsPrimary = true } }
            }));
    }

    // ---------- BR-PRO-07 / BR-PRO-20 / EX-PRO-01: chỉnh sửa & phân công lại ----------

    [Fact]
    public async Task UpdateTask_ShouldReassign_AndRecordDeadlineAndAssigneeHistory()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var task = await f.NewTaskAsync(milestone.Id, deadlineInDays: 5);
        var newDeadline = ProgressFixture.Start.AddDays(9);

        var updated = await f.Tasks(f.SupervisorId, "Lecturer").UpdateTaskAsync(task.Id, new UpdateTaskRequest
        {
            Title = task.Title,
            Description = task.Description,
            Weight = task.Weight,
            Deadline = newDeadline,
            Assignees = new List<TaskAssigneeRequest> { new() { StudentId = f.LeaderId, IsPrimary = true } },
            RowVersion = task.RowVersion
        });

        Assert.Equal(newDeadline, updated.Deadline);
        var assignee = Assert.Single(updated.Assignees);
        Assert.Equal(f.LeaderId, assignee.StudentId);

        var deadlineHistory = await f.Context.ProgressHistories.SingleAsync(h => h.Action == ProgressAction.TaskDeadlineChanged);
        Assert.Equal(ProgressFixture.Start.AddDays(5), deadlineHistory.PreviousDeadline);
        Assert.Equal(newDeadline, deadlineHistory.NewDeadline);
        Assert.True(await f.Context.ProgressHistories.AnyAsync(h => h.Action == ProgressAction.TaskReassigned));
    }

    [Fact]
    public async Task UpdateTask_ShouldThrowArgumentException_WhenNewDeadlineIsNotInTheFuture()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var task = await f.NewTaskAsync(milestone.Id);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            f.Tasks(f.SupervisorId, "Lecturer").UpdateTaskAsync(task.Id, new UpdateTaskRequest
            {
                Title = task.Title,
                Description = task.Description,
                Weight = task.Weight,
                Deadline = ProgressFixture.Start.AddHours(-1),
                Assignees = new List<TaskAssigneeRequest> { new() { StudentId = f.MemberId, IsPrimary = true } },
                RowVersion = task.RowVersion
            }));
    }

    // ---------- BR-PRO-09 / BR-PRO-10 / EX-PRO-02: cập nhật tiến độ ----------

    [Fact]
    public async Task UpdateProgress_ShouldSucceed_WhenCalledByAssignedMember_AndWriteHistory()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var task = await f.NewTaskAsync(milestone.Id);

        var updated = await f.MemberWorkAsync(task, 60);

        Assert.Equal(ProjectTaskStatus.InProgress, updated.Status);
        Assert.Equal(60, updated.ProgressPercent);
        Assert.Equal("https://github.com/team/repo/pull/1", updated.EvidenceUrl);

        var history = await f.Context.ProgressHistories.SingleAsync(h => h.Action == ProgressAction.TaskProgressUpdated);
        Assert.Equal(f.MemberId, history.ActorId);
        Assert.Equal("ToDo", history.PreviousStatus);
        Assert.Equal("InProgress", history.NewStatus);
        Assert.Equal(0, history.PreviousProgress);
        Assert.Equal(60, history.NewProgress);
    }

    [Fact]
    public async Task UpdateProgress_ShouldThrowUnauthorized_WhenStudentIsNotAssigned()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var task = await f.NewTaskAsync(milestone.Id); // chỉ giao cho Member

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            f.Tasks(f.LeaderId, "Student").UpdateTaskProgressAsync(task.Id, new UpdateTaskProgressRequest
            {
                Status = ProjectTaskStatus.InProgress,
                ProgressPercent = 10,
                RowVersion = task.RowVersion
            }));
    }

    [Fact]
    public async Task UpdateProgress_ShouldThrowArgumentException_WhenMemberTriesToSetCompleted()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var task = await f.NewTaskAsync(milestone.Id);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            f.Tasks(f.MemberId, "Student").UpdateTaskProgressAsync(task.Id, new UpdateTaskProgressRequest
            {
                Status = ProjectTaskStatus.Completed,
                ProgressPercent = 100,
                RowVersion = task.RowVersion
            }));
    }

    [Fact]
    public async Task UpdateProgress_ShouldRequireReason_WhenBlocked()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var task = await f.NewTaskAsync(milestone.Id);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            f.Tasks(f.MemberId, "Student").UpdateTaskProgressAsync(task.Id, new UpdateTaskProgressRequest
            {
                Status = ProjectTaskStatus.Blocked,
                ProgressPercent = 20,
                RowVersion = task.RowVersion
            }));

        var blocked = await f.Tasks(f.MemberId, "Student").UpdateTaskProgressAsync(task.Id, new UpdateTaskProgressRequest
        {
            Status = ProjectTaskStatus.Blocked,
            ProgressPercent = 20,
            BlockedReason = "Waiting for server access",
            RowVersion = task.RowVersion
        });

        Assert.Equal(ProjectTaskStatus.Blocked, blocked.Status);
        Assert.Equal("Waiting for server access", blocked.BlockedReason);
        Assert.True(await f.Context.ProgressHistories.AnyAsync(h => h.Action == ProgressAction.TaskBlocked));
    }

    [Fact]
    public async Task UpdateProgress_ShouldThrowArgumentException_WhenEvidenceIsNotHttpUrl()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var task = await f.NewTaskAsync(milestone.Id);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            f.Tasks(f.MemberId, "Student").UpdateTaskProgressAsync(task.Id, new UpdateTaskProgressRequest
            {
                Status = ProjectTaskStatus.InProgress,
                ProgressPercent = 50,
                EvidenceUrl = "C:\\report.docx",
                RowVersion = task.RowVersion
            }));
    }

    [Fact]
    public async Task UpdateProgress_ShouldThrowInvalidOperation_WhenProjectIsClosed()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var task = await f.NewTaskAsync(milestone.Id);

        var topic = await f.Context.Topics.FirstAsync(t => t.Id == f.TopicId);
        topic.Status = TopicStatus.Closed;
        await f.Context.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => f.MemberWorkAsync(task, 10));
    }

    // ---------- BR-PRO-14: gửi yêu cầu xác nhận ----------

    [Fact]
    public async Task SubmitForReview_ShouldThrowUnauthorized_WhenCalledByPlainMember()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var worked = await f.MemberWorkAsync(await f.NewTaskAsync(milestone.Id), 100);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            f.Tasks(f.MemberId, "Student").SubmitForReviewAsync(worked.Id,
                new SubmitTaskReviewRequest { RowVersion = worked.RowVersion }));
    }

    [Fact]
    public async Task SubmitForReview_ShouldThrowInvalidOperation_WhenProgressBelow100()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var worked = await f.MemberWorkAsync(await f.NewTaskAsync(milestone.Id), 80);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            f.Tasks(f.LeaderId, "Student").SubmitForReviewAsync(worked.Id,
                new SubmitTaskReviewRequest { RowVersion = worked.RowVersion }));
    }

    [Fact]
    public async Task SubmitForReview_ShouldNotComplete_UntilSupervisorConfirms()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var worked = await f.MemberWorkAsync(await f.NewTaskAsync(milestone.Id), 100);

        var submitted = await f.Tasks(f.LeaderId, "Student").SubmitForReviewAsync(worked.Id,
            new SubmitTaskReviewRequest { Note = "Ready", RowVersion = worked.RowVersion });

        Assert.Equal(ProjectTaskStatus.SubmittedForReview, submitted.Status);
        Assert.Null(submitted.CompletedAt);

        // Khi đang chờ duyệt, thành viên không được sửa tiếp.
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.MemberWorkAsync(submitted, 90));
    }

    // ---------- BR-PRO-15/16/17 + EX-PRO-03: Supervisor review ----------

    [Fact]
    public async Task Review_ShouldComplete_AfterLeaderSubmission()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();

        var completed = await f.CompleteTaskAsync(await f.NewTaskAsync(milestone.Id));

        Assert.Equal(ProjectTaskStatus.Completed, completed.Status);
        Assert.Equal(100, completed.ProgressPercent);
        Assert.NotNull(completed.CompletedAt);
        Assert.Contains(completed.Feedbacks, x => x.Kind == FeedbackKind.Approval);
        Assert.True(await f.Context.ProgressHistories.AnyAsync(h => h.Action == ProgressAction.TaskCompleted));
    }

    [Fact]
    public async Task Review_ShouldAllowDirectCompletion_WithoutLeaderRequest()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var task = await f.NewTaskAsync(milestone.Id);

        var result = await f.Tasks(f.SupervisorId, "Lecturer").ReviewTaskAsync(task.Id,
            new ReviewTaskRequest { Decision = ProjectTaskStatus.Completed, RowVersion = task.RowVersion });

        Assert.Equal(ProjectTaskStatus.Completed, result.Status);
        Assert.True(await f.Context.ProgressHistories.AnyAsync(h => h.Action == ProgressAction.TaskCompleted));
    }

    [Fact]
    public async Task Review_ShouldRequireComment_WhenRequestingRevision()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var task = await f.NewTaskAsync(milestone.Id);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            f.Tasks(f.SupervisorId, "Lecturer").ReviewTaskAsync(task.Id,
                new ReviewTaskRequest { Decision = ProjectTaskStatus.RevisionRequired, RowVersion = task.RowVersion }));
    }

    [Fact]
    public async Task Review_RevisionRequired_ShouldStoreFeedback_AndLetMemberContinue()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var worked = await f.MemberWorkAsync(await f.NewTaskAsync(milestone.Id), 100);
        var submitted = await f.Tasks(f.LeaderId, "Student").SubmitForReviewAsync(worked.Id,
            new SubmitTaskReviewRequest { RowVersion = worked.RowVersion });

        var revision = await f.Tasks(f.SupervisorId, "Lecturer").ReviewTaskAsync(submitted.Id,
            new ReviewTaskRequest
            {
                Decision = ProjectTaskStatus.RevisionRequired,
                Comment = "Add test evidence.",
                RowVersion = submitted.RowVersion
            });

        Assert.Equal(ProjectTaskStatus.RevisionRequired, revision.Status);
        Assert.Contains(revision.Feedbacks, x => x.Kind == FeedbackKind.RevisionRequest && x.Content == "Add test evidence.");

        var continued = await f.MemberWorkAsync(revision, 100);
        Assert.Equal(ProjectTaskStatus.InProgress, continued.Status);
    }

    [Fact]
    public async Task Review_ShouldThrowInvalidOperation_WhenTaskAlreadyCompleted()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var completed = await f.CompleteTaskAsync(await f.NewTaskAsync(milestone.Id));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            f.Tasks(f.SupervisorId, "Lecturer").ReviewTaskAsync(completed.Id,
                new ReviewTaskRequest { Decision = ProjectTaskStatus.Completed, RowVersion = completed.RowVersion }));
    }

    [Fact]
    public async Task Review_ShouldThrowUnauthorized_WhenCalledByLeader()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var task = await f.NewTaskAsync(milestone.Id);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            f.Tasks(f.LeaderId, "Student").ReviewTaskAsync(task.Id,
                new ReviewTaskRequest { Decision = ProjectTaskStatus.Completed, RowVersion = task.RowVersion }));
    }

    // ---------- BR-PRO-19: Feedback ----------

    [Fact]
    public async Task AddFeedback_ShouldBeVisibleToMembers_AndRejectedForStudents()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var task = await f.NewTaskAsync(milestone.Id);

        var feedback = await f.Feedback(f.SupervisorId, "Lecturer").AddFeedbackAsync(task.Id,
            new CreateTaskFeedbackRequest { Content = "Please add unit tests." });

        Assert.Equal(FeedbackKind.Comment, feedback.Kind);
        Assert.Equal("Dr. Supervisor", feedback.AuthorName);

        var visible = (await f.Milestones(f.MemberId, "Student").GetMilestonesAsync(f.TopicId)).Single().Tasks.Single();
        Assert.Single(visible.Feedbacks);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            f.Feedback(f.LeaderId, "Student").AddFeedbackAsync(task.Id,
                new CreateTaskFeedbackRequest { Content = "x" }));
    }
}
