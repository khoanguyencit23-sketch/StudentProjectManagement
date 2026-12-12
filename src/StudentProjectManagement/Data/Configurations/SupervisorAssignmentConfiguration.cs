using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Data.Configurations;

public sealed class SupervisorAssignmentConfiguration : IEntityTypeConfiguration<SupervisorAssignment>
{
    public void Configure(EntityTypeBuilder<SupervisorAssignment> builder)
    {
        builder.ToTable("SupervisorAssignments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.AssignedAt).IsRequired();

        builder.HasOne(x => x.Registration)
            .WithMany(x => x.SupervisorAssignments)
            .HasForeignKey(x => x.RegistrationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Lecturer)
            .WithMany()
            .HasForeignKey(x => x.LecturerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.AssignedByUser)
            .WithMany()
            .HasForeignKey(x => x.AssignedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // A registration can have only one current assignment. Cancelled assignments remain as history.
        builder.HasIndex(x => x.RegistrationId)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [Status] IN (0, 1)");
        builder.HasIndex(x => x.LecturerId);
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
