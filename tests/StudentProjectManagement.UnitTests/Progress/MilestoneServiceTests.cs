using Microsoft.EntityFrameworkCore;
using StudentProjectManagement.Application.Progress.DTOs;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.UnitTests.Progress;

public sealed class MilestoneServiceTests
{
    [Fact]
    public async Task CreateMilestone_ShouldSucceed_WhenCalledBySupervisor()
    {
        var f = await ProgressFixture.CreateAsync();

        var result = await f.NewMilestoneAsync();

        Assert.Equal(MilestoneStatus.Planned, result.Status);
        Assert.False(result.IsOverdue);
        Assert.Equal(f.TopicId, result.ProjectId);
    }

    [Fact]
    public async Task CreateMilestone_ShouldThrowUnauthorized_WhenLecturerIsNotSupervisorOfProject()
    {
        var f = await ProgressFixture.CreateAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            f.Milestones(f.OtherLecturerId, "Lecturer").CreateMilestoneAsync(f.TopicId, new CreateMilestoneRequest
            {
                Title = "M",
                Description = "D",
                Deadline = ProgressFixture.Start.AddDays(5)
            }));
    }

    [Fact]
    public async Task CreateMilestone_ShouldThrowUnauthorized_WhenCalledByStudent()
    {
        var f = await ProgressFixture.CreateAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            f.Milestones(f.LeaderId, "Student").CreateMilestoneAsync(f.TopicId, new CreateMilestoneRequest
            {
                Title = "M",
                Description = "D",
                Deadline = ProgressFixture.Start.AddDays(5)
            }));
    }

    [Fact]
    public async Task CreateMilestone_ShouldThrowArgumentException_WhenDeadlineIsInThePast()
    {
        var f = await ProgressFixture.CreateAsync();

        await Assert.ThrowsAsync<ArgumentException>(() => f.NewMilestoneAsync(deadlineInDays: -1));
    }

    [Fact]
    public async Task CreateMilestone_ShouldThrowInvalidOperation_WhenProjectIsClosed()
    {
        var f = await ProgressFixture.CreateAsync(TopicStatus.Closed);

        await Assert.ThrowsAsync<InvalidOperationException>(() => f.NewMilestoneAsync());
    }

    [Fact]
    public async Task GetMilestones_ShouldReturnMilestonesWithTasks_ForMembers()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        await f.NewTaskAsync(milestone.Id);

        var asMember = await f.Milestones(f.MemberId, "Student").GetMilestonesAsync(f.TopicId);
        var asLeader = await f.Milestones(f.LeaderId, "Student").GetMilestonesAsync(f.TopicId);

        Assert.Single(asMember);
        Assert.Single(asMember.First().Tasks);
        Assert.Single(asLeader);
    }

    [Fact]
    public async Task GetMilestones_ShouldThrowUnauthorized_WhenStudentIsNotInGroup()
    {
        var f = await ProgressFixture.CreateAsync();
        await f.NewMilestoneAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            f.Milestones(f.OutsiderId, "Student").GetMilestonesAsync(f.TopicId));
    }

    [Fact]
    public async Task UpdateMilestone_ShouldThrowArgumentException_WhenNewDeadlineIsNotInTheFuture()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            f.Milestones(f.SupervisorId, "Lecturer").UpdateMilestoneAsync(milestone.Id, new UpdateMilestoneRequest
            {
                Title = milestone.Title,
                Description = milestone.Description,
                Deadline = ProgressFixture.Start.AddDays(-1),
                Status = MilestoneStatus.InProgress,
                RowVersion = milestone.RowVersion
            }));
    }

    [Fact]
    public async Task UpdateMilestone_ShouldRecordOldAndNewDeadline_WhenDeadlineChanges()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync(deadlineInDays: 10);
        var newDeadline = ProgressFixture.Start.AddDays(20);

        var updated = await f.Milestones(f.SupervisorId, "Lecturer").UpdateMilestoneAsync(milestone.Id, new UpdateMilestoneRequest
        {
            Title = milestone.Title,
            Description = milestone.Description,
            Deadline = newDeadline,
            Status = MilestoneStatus.InProgress,
            RowVersion = milestone.RowVersion
        });

        Assert.Equal(newDeadline, updated.Deadline);
        Assert.Equal(MilestoneStatus.InProgress, updated.Status);

        var history = await f.Context.ProgressHistories
            .SingleAsync(h => h.Action == ProgressAction.MilestoneDeadlineChanged);
        Assert.Equal(ProgressFixture.Start.AddDays(10), history.PreviousDeadline);
        Assert.Equal(newDeadline, history.NewDeadline);
    }

    [Fact]
    public async Task UpdateMilestone_ShouldThrowArgumentException_WhenStatusIsCompleted()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            f.Milestones(f.SupervisorId, "Lecturer").UpdateMilestoneAsync(milestone.Id, new UpdateMilestoneRequest
            {
                Title = milestone.Title,
                Description = milestone.Description,
                Deadline = milestone.Deadline,
                Status = MilestoneStatus.Completed,
                RowVersion = milestone.RowVersion
            }));
    }

    [Fact]
    public async Task CompleteMilestone_ShouldThrowInvalidOperation_WhenTasksAreNotCompleted()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        await f.NewTaskAsync(milestone.Id);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            f.Milestones(f.SupervisorId, "Lecturer").CompleteMilestoneAsync(milestone.Id,
                new CompleteMilestoneRequest { RowVersion = milestone.RowVersion }));
    }

    [Fact]
    public async Task CompleteMilestone_ShouldThrowInvalidOperation_WhenMilestoneHasNoTasks()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            f.Milestones(f.SupervisorId, "Lecturer").CompleteMilestoneAsync(milestone.Id,
                new CompleteMilestoneRequest { RowVersion = milestone.RowVersion }));
    }

    [Fact]
    public async Task CompleteMilestone_ShouldSucceed_WhenAllTasksCompleted_AndOnlySupervisorConfirms()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var task = await f.NewTaskAsync(milestone.Id);
        await f.CompleteTaskAsync(task);

        var fresh = (await f.Milestones(f.SupervisorId, "Lecturer").GetMilestonesAsync(f.TopicId)).Single();

        // Group Leader không được xác nhận thay Supervisor.
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            f.Milestones(f.LeaderId, "Student").CompleteMilestoneAsync(milestone.Id,
                new CompleteMilestoneRequest { RowVersion = fresh.RowVersion }));

        var result = await f.Milestones(f.SupervisorId, "Lecturer").CompleteMilestoneAsync(milestone.Id,
            new CompleteMilestoneRequest { Note = "All good", RowVersion = fresh.RowVersion });

        Assert.Equal(MilestoneStatus.Completed, result.Status);
        Assert.NotNull(result.CompletedAt);
        Assert.Equal(100.0, result.ProgressPercent);
    }
}
