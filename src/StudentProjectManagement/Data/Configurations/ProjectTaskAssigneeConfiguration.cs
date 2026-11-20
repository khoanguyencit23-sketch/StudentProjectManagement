using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentProjectManagement.Domain.Entities;

namespace StudentProjectManagement.Infrastructure.Persistence.Configurations;

public sealed class ProjectTaskAssigneeConfiguration : IEntityTypeConfiguration<ProjectTaskAssignee>
{
    public void Configure(EntityTypeBuilder<ProjectTaskAssignee> builder)
    {
        builder.ToTable("ProjectTaskAssignees");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.IsPrimary)
            .IsRequired();

        builder.HasOne(x => x.Task)
            .WithMany(x => x.Assignees)
            .HasForeignKey(x => x.TaskId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Một sinh viên chỉ được giao một lần cho cùng một Task (bản ghi chưa xóa mềm).
        builder.HasIndex(x => new { x.TaskId, x.StudentId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
