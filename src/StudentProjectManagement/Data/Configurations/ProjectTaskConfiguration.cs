using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
<<<<<<< HEAD
=======
<<<<<<< HEAD:src/StudentProjectManagement/Data/Configurations/ProjectTaskConfiguration.cs
>>>>>>> 96777202c7845813f6ba2e8e69f998c1d2a13306
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Data.Configurations;

public sealed class ProjectTaskConfiguration : IEntityTypeConfiguration<ProjectTask>
{
    public void Configure(EntityTypeBuilder<ProjectTask> b)
    {
        b.ToTable("ProjectTasks"); b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(250).IsRequired();
        b.Property(x => x.Description).HasMaxLength(2000);
        b.Property(x => x.Result).HasMaxLength(2000);
        b.Property(x => x.EvidenceUrl).HasMaxLength(1000);
        b.Property(x => x.BlockedReason).HasMaxLength(1000);
        b.Property(x => x.CompletionPercent).HasPrecision(5, 2);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasOne(x => x.Milestone).WithMany(x => x.Tasks).HasForeignKey(x => x.MilestoneId).OnDelete(DeleteBehavior.Restrict);
        b.HasQueryFilter(x => !x.IsDeleted);
<<<<<<< HEAD
=======
=======
using StudentProjectManagement.Domain.Entities;

namespace StudentProjectManagement.Infrastructure.Persistence.Configurations;

public sealed class ProjectTaskConfiguration : IEntityTypeConfiguration<ProjectTask>
{
    public void Configure(EntityTypeBuilder<ProjectTask> builder)
    {
        builder.ToTable("ProjectTasks");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(x => x.Deadline)
            .IsRequired();

        builder.Property(x => x.Weight)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired();

        builder.Property(x => x.ProgressPercent)
            .IsRequired();

        builder.Property(x => x.ResultNote)
            .HasMaxLength(2000);

        builder.Property(x => x.EvidenceUrl)
            .HasMaxLength(1000);

        builder.Property(x => x.BlockedReason)
            .HasMaxLength(1000);

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasOne(x => x.Milestone)
            .WithMany(x => x.Tasks)
            .HasForeignKey(x => x.MilestoneId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9:src/StudentProjectManagement.Infrastructure/Persistence/Configurations/ProjectTaskConfiguration.cs
>>>>>>> 96777202c7845813f6ba2e8e69f998c1d2a13306
    }
}
