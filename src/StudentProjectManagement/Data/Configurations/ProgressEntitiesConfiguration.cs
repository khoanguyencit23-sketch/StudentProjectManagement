using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Data.Configurations;

public sealed class TaskAssigneeConfiguration : IEntityTypeConfiguration<TaskAssignee>
{
    public void Configure(EntityTypeBuilder<TaskAssignee> b)
    {
        b.ToTable("TaskAssignees");
        b.HasKey(x => x.Id);
        b.HasOne(x => x.Task).WithMany(x => x.Assignees).HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.TaskId, x.StudentId }).IsUnique().HasFilter("[IsDeleted] = 0");
        // BR-PRO-06: one active assignee per task.
        b.HasIndex(x => x.TaskId).IsUnique().HasFilter("[IsDeleted] = 0");
        b.HasQueryFilter(x => !x.IsDeleted);
    }
}

public sealed class ProgressHistoryConfiguration : IEntityTypeConfiguration<ProgressHistory>
{
    public void Configure(EntityTypeBuilder<ProgressHistory> b)
    {
        b.ToTable("ProgressHistories", table => table.HasCheckConstraint(
            "CK_ProgressHistories_TaskOrMilestone",
            "([TaskId] IS NOT NULL AND [MilestoneId] IS NULL) OR ([TaskId] IS NULL AND [MilestoneId] IS NOT NULL)"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Action).HasMaxLength(100).IsRequired();
        b.Property(x => x.PreviousValue).HasColumnType("nvarchar(max)");
        b.Property(x => x.NewValue).HasColumnType("nvarchar(max)");
        b.HasOne(x => x.Task).WithMany().HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Milestone).WithMany().HasForeignKey(x => x.MilestoneId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.TaskId);
        b.HasIndex(x => x.MilestoneId);
        b.HasQueryFilter(x => !x.IsDeleted);
    }
}

public sealed class TaskFeedbackConfiguration : IEntityTypeConfiguration<TaskFeedback>
{
    public void Configure(EntityTypeBuilder<TaskFeedback> b)
    {
        b.ToTable("TaskFeedbacks");
        b.HasKey(x => x.Id);
        b.Property(x => x.Content).HasMaxLength(2000).IsRequired();
        b.HasOne(x => x.Task).WithMany().HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Restrict);
        b.HasQueryFilter(x => !x.IsDeleted);
    }
}
