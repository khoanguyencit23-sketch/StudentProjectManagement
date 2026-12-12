using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Data.Configurations;

public sealed class GroupInvitationConfiguration : IEntityTypeConfiguration<GroupInvitation>
{
    public void Configure(EntityTypeBuilder<GroupInvitation> builder)
    {
        builder.ToTable("GroupInvitations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Status).IsRequired();
        builder.HasOne(x => x.InvitedStudent).WithMany().HasForeignKey(x => x.InvitedStudentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.InvitedByStudent).WithMany().HasForeignKey(x => x.InvitedByStudentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.InvitedStudentId, x.Status });
        builder.HasIndex(x => new { x.GroupId, x.InvitedStudentId, x.Status });
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
