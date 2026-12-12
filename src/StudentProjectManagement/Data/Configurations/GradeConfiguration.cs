using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Data.Configurations;

public sealed class GradeConfiguration : IEntityTypeConfiguration<Grade>
{
    public void Configure(EntityTypeBuilder<Grade> builder)
    {
        builder.ToTable("Grades");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TotalScore).IsRequired();
        builder.Property(x => x.Comment).HasMaxLength(1000);
        builder.Property(x => x.EvaluationType).HasMaxLength(50).IsRequired().HasDefaultValue("Supervisor");
        builder.Property(x => x.IsLocked).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.IsSystemGenerated).IsRequired().HasDefaultValue(false);

        builder.HasOne(x => x.TopicRegistration)
            .WithMany()
            .HasForeignKey(x => x.TopicRegistrationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Grader)
            .WithMany()
            .HasForeignKey(x => x.GradedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.StudentUser)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TopicRegistrationId, x.StudentId, x.EvaluationType })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [EvaluationType] IN (N'Supervisor', N'Chairman', N'Reviewer')");

        builder.HasMany(x => x.Details)
            .WithOne(x => x.Grade)
            .HasForeignKey(x => x.GradeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public sealed class EvaluationCriteriaConfiguration : IEntityTypeConfiguration<EvaluationCriteria>
{
    public void Configure(EntityTypeBuilder<EvaluationCriteria> builder)
    {
        builder.ToTable("EvaluationCriteria");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.MaxScore).IsRequired();
        builder.Property(x => x.Weight).IsRequired();

        builder.HasMany(x => x.GradeDetails)
            .WithOne(x => x.Criteria)
            .HasForeignKey(x => x.CriteriaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public sealed class GradeDetailConfiguration : IEntityTypeConfiguration<GradeDetail>
{
    public void Configure(EntityTypeBuilder<GradeDetail> builder)
    {
        builder.ToTable("GradeDetails");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Score).IsRequired();
        builder.Property(x => x.Comment).HasMaxLength(500);

        builder.HasOne(x => x.Grade)
            .WithMany(x => x.Details)
            .HasForeignKey(x => x.GradeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Criteria)
            .WithMany(x => x.GradeDetails)
            .HasForeignKey(x => x.CriteriaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
