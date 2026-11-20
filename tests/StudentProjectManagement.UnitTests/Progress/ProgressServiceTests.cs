using StudentProjectManagement.Application.Progress.Interfaces;
using StudentProjectManagement.Domain.Enums;

namespace StudentProjectManagement.UnitTests.Progress;

public sealed class ProgressServiceTests
{
    [Fact]
    public async Task Dashboard_ShouldCalculateWeightedProgress()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var light = await f.NewTaskAsync(milestone.Id, "Light", weight: 1);
        await f.NewTaskAsync(milestone.Id, "Heavy", weight: 3);
        await f.MemberWorkAsync(light, 100);

        var dashboard = await f.Progress(f.SupervisorId, "Lecturer").GetProjectProgressAsync(f.TopicId);

        // (1 × 100 + 3 × 0) / (1 + 3) = 25
        Assert.Equal(25.0, dashboard.OverallProgressPercent);
        Assert.Equal(2, dashboard.TotalTasks);
        Assert.Equal(25.0, dashboard.Milestones.Single().ProgressPercent);
        Assert.Equal(f.LeaderId, dashboard.GroupLeaderId);
        Assert.Equal("Supervisor", dashboard.YourRole);
    }

    [Fact]
    public async Task Dashboard_ShouldTreatTasksEquallyWhenWeightsAreDefault()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var first = await f.NewTaskAsync(milestone.Id, "A");
        await f.NewTaskAsync(milestone.Id, "B");
        await f.MemberWorkAsync(first, 100);

        var dashboard = await f.Progress(f.SupervisorId, "Lecturer").GetProjectProgressAsync(f.TopicId);

        Assert.Equal(50.0, dashboard.OverallProgressPercent);
    }

    [Fact]
    public async Task Dashboard_ShouldHideMemberDetails_FromPlainMember_ButShowToLeaderAndSupervisor()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        await f.NewTaskAsync(milestone.Id);

        var asMember = await f.Progress(f.MemberId, "Student").GetProjectProgressAsync(f.TopicId);
        var asLeader = await f.Progress(f.LeaderId, "Student").GetProjectProgressAsync(f.TopicId);
        var asSupervisor = await f.Progress(f.SupervisorId, "Lecturer").GetProjectProgressAsync(f.TopicId);

        Assert.Empty(asMember.Members);
        Assert.Equal("Member", asMember.YourRole);
        Assert.Equal(2, asLeader.Members.Count);
        Assert.Contains(asLeader.Members, m => m.IsLeader && m.StudentId == f.LeaderId);
        Assert.Equal(2, asSupervisor.Members.Count);
    }

    [Fact]
    public async Task Dashboard_ShouldThrowUnauthorized_ForStudentOutsideGroup_AndOtherLecturer()
    {
        var f = await ProgressFixture.CreateAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            f.Progress(f.OutsiderId, "Student").GetProjectProgressAsync(f.TopicId));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            f.Progress(f.OtherLecturerId, "Lecturer").GetProjectProgressAsync(f.TopicId));
    }

    [Fact]
    public async Task Dashboard_ShouldFlagOverdueAndDueSoonTasks_WithoutStoringOverdueStatus()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync(deadlineInDays: 30);
        await f.NewTaskAsync(milestone.Id, "Late task", deadlineInDays: 2);
        await f.NewTaskAsync(milestone.Id, "Soon task", deadlineInDays: 6);
        await f.NewTaskAsync(milestone.Id, "Far task", deadlineInDays: 20);

        f.Time.Set(ProgressFixture.Start.AddDays(4));
        var dashboard = await f.Progress(f.SupervisorId, "Lecturer").GetProjectProgressAsync(f.TopicId);

        Assert.Equal(1, dashboard.OverdueTasks);
        Assert.Equal("Late task", Assert.Single(dashboard.OverdueTaskList).Title);
        Assert.Equal("Soon task", Assert.Single(dashboard.DueSoonTaskList).Title);

        var milestones = await f.Milestones(f.SupervisorId, "Lecturer").GetMilestonesAsync(f.TopicId);
        var late = milestones.Single().Tasks.Single(t => t.Title == "Late task");
        Assert.True(late.IsOverdue);
        Assert.Equal(ProjectTaskStatus.ToDo, late.Status); // Overdue chỉ là cảnh báo, không đổi Status
    }

    [Fact]
    public async Task History_ShouldListChangesNewestFirst_AndFilterByTask()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var task = await f.NewTaskAsync(milestone.Id);
        f.Time.Set(ProgressFixture.Start.AddHours(1));
        await f.MemberWorkAsync(task, 40);

        var all = await f.Progress(f.MemberId, "Student").GetProgressHistoryAsync(f.TopicId, null, 1, 20);
        var forTask = await f.Progress(f.MemberId, "Student").GetProgressHistoryAsync(f.TopicId, task.Id, 1, 20);

        Assert.Equal(3, all.TotalCount); // MilestoneCreated, TaskCreated, TaskProgressUpdated
        Assert.Equal(StudentProjectManagement.Domain.Enums.ProgressAction.TaskProgressUpdated, all.Items.First().Action);
        Assert.Equal(2, forTask.TotalCount);
        Assert.All(forTask.Items, h => Assert.Equal(task.Id, h.TaskId));
        Assert.Contains(all.Items, h => h.ActorName == "Dr. Supervisor");
    }

    [Fact]
    public async Task History_ShouldThrowUnauthorized_ForOutsider()
    {
        var f = await ProgressFixture.CreateAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            f.Progress(f.OutsiderId, "Student").GetProgressHistoryAsync(f.TopicId, null, 1, 20));
    }

    [Fact]
    public async Task Access_ShouldResolveProjectRoles_FromMembershipNotOnlyRole()
    {
        var f = await ProgressFixture.CreateAsync();

        Assert.Equal(ProjectRole.Leader, (await f.Access(f.LeaderId, "Student").GetAccessAsync(f.TopicId)).Role);
        Assert.Equal(ProjectRole.Member, (await f.Access(f.MemberId, "Student").GetAccessAsync(f.TopicId)).Role);
        Assert.Equal(ProjectRole.None, (await f.Access(f.OutsiderId, "Student").GetAccessAsync(f.TopicId)).Role);
        Assert.Equal(ProjectRole.Supervisor, (await f.Access(f.SupervisorId, "Lecturer").GetAccessAsync(f.TopicId)).Role);
        Assert.Equal(ProjectRole.None, (await f.Access(f.OtherLecturerId, "Lecturer").GetAccessAsync(f.TopicId)).Role);
        Assert.Equal(ProjectRole.Admin, (await f.Access(Guid.NewGuid(), "Admin").GetAccessAsync(f.TopicId)).Role);
    }

    [Fact]
    public async Task Access_ShouldRemoveFormerMember_WhenRegistrationIsNoLongerApproved()
    {
        var f = await ProgressFixture.CreateAsync();
        var milestone = await f.NewMilestoneAsync();
        var task = await f.NewTaskAsync(milestone.Id);

        var registration = f.Context.TopicRegistrations.Single(r => r.StudentId == f.MemberId);
        registration.Status = RegistrationStatus.Rejected;
        await f.Context.SaveChangesAsync();

        // EX-PRO-04: thành viên cũ không còn quyền cập nhật tiến độ nhóm.
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.MemberWorkAsync(task, 10));
    }
}
