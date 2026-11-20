using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Data.Configurations;

public sealed class StudentGroupConfiguration : IEntityTypeConfiguration<StudentGroup>
{
    public void Configure(EntityTypeBuilder<StudentGroup> builder)
    {
        builder.ToTable("StudentGroups");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasOne(x => x.Leader).WithMany().HasForeignKey(x => x.LeaderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.Members).WithOne(x => x.Group).HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.LeaderId);
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public sealed class GroupMemberConfiguration : IEntityTypeConfiguration<GroupMember>
{
    public void Configure(EntityTypeBuilder<GroupMember> builder)
    {
        builder.ToTable("GroupMembers");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.MemberRole).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.InvitationStatus).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.InvitedAt).IsRequired();
        builder.HasOne(x => x.Group).WithMany(x => x.Members).HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.InvitedByStudent).WithMany().HasForeignKey(x => x.InvitedByStudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.GroupId, x.StudentId }).IsUnique().HasFilter("[IsDeleted] = 0");
        // Several pending invitations are allowed, but a student can only join one active group.
        builder.HasIndex(x => x.StudentId).IsUnique()
            .HasFilter("[InvitationStatus] = 'Joined' AND [IsDeleted] = 0");
        builder.HasIndex(x => new { x.StudentId, x.InvitationStatus });
        builder.HasIndex(x => x.InvitedByStudentId);
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
