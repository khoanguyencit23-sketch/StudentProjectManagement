using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Data.Configurations;

public sealed class DefenseCommitteeConfiguration : IEntityTypeConfiguration<DefenseCommittee>
{
    public void Configure(EntityTypeBuilder<DefenseCommittee> builder)
    {
        builder.ToTable("DefenseCommittees");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Location).HasMaxLength(200);
        builder.Property(x => x.Note).HasMaxLength(500);

        builder.HasMany(x => x.Members)
            .WithOne(x => x.Committee)
            .HasForeignKey(x => x.CommitteeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Slots)
            .WithOne(x => x.Committee)
            .HasForeignKey(x => x.CommitteeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public sealed class CommitteeMemberConfiguration : IEntityTypeConfiguration<CommitteeMember>
{
    public void Configure(EntityTypeBuilder<CommitteeMember> builder)
    {
        builder.ToTable("CommitteeMembers");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.MemberRole).HasMaxLength(50).IsRequired();

        builder.HasOne(x => x.Committee)
            .WithMany(x => x.Members)
            .HasForeignKey(x => x.CommitteeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Lecturer)
            .WithMany()
            .HasForeignKey(x => x.LecturerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public sealed class DefenseSlotConfiguration : IEntityTypeConfiguration<DefenseSlot>
{
    public void Configure(EntityTypeBuilder<DefenseSlot> builder)
    {
        builder.ToTable("DefenseSlots");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Room).HasMaxLength(100);
        builder.Property(x => x.Status).HasMaxLength(50).IsRequired();
        builder.Property(x => x.EndTime).IsRequired();

        builder.HasOne(x => x.Committee)
            .WithMany(x => x.Slots)
            .HasForeignKey(x => x.CommitteeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.TopicRegistration)
            .WithMany()
            .HasForeignKey(x => x.TopicRegistrationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}


public sealed class StudentDefenseResultConfiguration : IEntityTypeConfiguration<StudentDefenseResult>
{
    public void Configure(EntityTypeBuilder<StudentDefenseResult> builder)
    {
        builder.ToTable("StudentDefenseResults");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AttendanceStatus).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ResultStatus).HasMaxLength(20).IsRequired();

        builder.HasIndex(x => new { x.DefenseSlotId, x.StudentId }).IsUnique();
        builder.HasIndex(x => new { x.TopicRegistrationId, x.StudentId });

        builder.HasOne(x => x.DefenseSlot)
            .WithMany(x => x.StudentResults)
            .HasForeignKey(x => x.DefenseSlotId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.TopicRegistration)
            .WithMany()
            .HasForeignKey(x => x.TopicRegistrationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.FinalLocker)
            .WithMany()
            .HasForeignKey(x => x.FinalLockedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
