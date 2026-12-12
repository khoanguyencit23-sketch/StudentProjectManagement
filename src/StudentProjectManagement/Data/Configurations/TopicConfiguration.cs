using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Data.Configurations;

public sealed class TopicConfiguration : IEntityTypeConfiguration<Topic>
{
    public void Configure(EntityTypeBuilder<Topic> builder)
    {
        builder.ToTable("Topics");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(x => x.Description)
            .IsRequired();

        builder.Property(x => x.Major)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.Domain)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.MaxSlots)
            .IsRequired();

        builder.Property(x => x.CurrentSlots)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired();

        builder.Property(x => x.IsStudentProposal)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(x => x.ProposedByStudentId).IsRequired(false);
        builder.Property(x => x.ProposalUrl).HasMaxLength(1000);
        builder.Property(x => x.ProposalReviewNotes).HasMaxLength(1000);

        builder.HasOne(x => x.ProposedByLecturer).WithMany().HasForeignKey(x => x.ProposedByLecturerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ProposedByGroup).WithMany().HasForeignKey(x => x.ProposedByGroupId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Supervisor)
            .WithMany()
            .HasForeignKey(x => x.SupervisorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ProposedByStudent)
            .WithMany()
            .HasForeignKey(x => x.ProposedByStudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Registrations)
            .WithOne(x => x.Topic)
            .HasForeignKey(x => x.TopicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
