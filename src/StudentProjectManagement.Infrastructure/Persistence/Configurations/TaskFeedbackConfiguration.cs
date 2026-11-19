using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentProjectManagement.Domain.Entities;

namespace StudentProjectManagement.Infrastructure.Persistence.Configurations;

public sealed class TaskFeedbackConfiguration : IEntityTypeConfiguration<TaskFeedback>
{
    public void Configure(EntityTypeBuilder<TaskFeedback> builder)
    {
        builder.ToTable("TaskFeedbacks");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Kind)
            .IsRequired();

        builder.Property(x => x.Content)
            .HasMaxLength(2000)
            .IsRequired();

        builder.HasOne(x => x.Task)
            .WithMany(x => x.Feedbacks)
            .HasForeignKey(x => x.TaskId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Author)
            .WithMany()
            .HasForeignKey(x => x.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
