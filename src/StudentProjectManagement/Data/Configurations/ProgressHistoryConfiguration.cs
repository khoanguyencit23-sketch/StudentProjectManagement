using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentProjectManagement.Domain.Entities;

namespace StudentProjectManagement.Infrastructure.Persistence.Configurations;

public sealed class ProgressHistoryConfiguration : IEntityTypeConfiguration<ProgressHistory>
{
    public void Configure(EntityTypeBuilder<ProgressHistory> builder)
    {
        builder.ToTable("ProgressHistories");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Action)
            .IsRequired();

        builder.Property(x => x.PreviousStatus)
            .HasMaxLength(50);

        builder.Property(x => x.NewStatus)
            .HasMaxLength(50);

        builder.Property(x => x.Content)
            .HasMaxLength(2000);

        builder.HasOne<Topic>()
            .WithMany()
            .HasForeignKey(x => x.TopicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Milestone>()
            .WithMany()
            .HasForeignKey(x => x.MilestoneId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ProjectTask>()
            .WithMany()
            .HasForeignKey(x => x.TaskId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Actor)
            .WithMany()
            .HasForeignKey(x => x.ActorId)
            .OnDelete(DeleteBehavior.Restrict);

        // Truy vấn lịch sử theo dự án, mới nhất trước.
        builder.HasIndex(x => new { x.TopicId, x.CreatedAt });

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
