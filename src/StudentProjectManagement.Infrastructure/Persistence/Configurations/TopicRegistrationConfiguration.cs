using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentProjectManagement.Domain.Entities;

namespace StudentProjectManagement.Infrastructure.Persistence.Configurations;

public sealed class TopicRegistrationConfiguration : IEntityTypeConfiguration<TopicRegistration>
{
    public void Configure(EntityTypeBuilder<TopicRegistration> builder)
    {
        builder.ToTable("TopicRegistrations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ProposalUrl)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(x => x.ReviewNotes)
            .HasMaxLength(1000);

        builder.Property(x => x.Status)
            .IsRequired();

        builder.HasOne(x => x.Topic)
            .WithMany(x => x.Registrations)
            .HasForeignKey(x => x.TopicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
