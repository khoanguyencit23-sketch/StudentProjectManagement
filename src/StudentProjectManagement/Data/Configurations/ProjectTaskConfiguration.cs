using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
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
        b.Property(x => x.UncompleteReason).HasMaxLength(1000);
        b.Property(x => x.CompletionPercent).HasPrecision(5, 2);
        b.Property(x => x.Weight).HasPrecision(8, 2);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasOne(x => x.Milestone).WithMany(x => x.Tasks).HasForeignKey(x => x.MilestoneId).OnDelete(DeleteBehavior.Restrict);
        b.HasQueryFilter(x => !x.IsDeleted);
    }
}
