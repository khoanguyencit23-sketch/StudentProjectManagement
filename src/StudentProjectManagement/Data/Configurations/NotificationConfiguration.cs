using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Data.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(180).IsRequired();
        builder.Property(x => x.Message).HasMaxLength(1200).IsRequired();
        builder.Property(x => x.Category).HasMaxLength(40).IsRequired();
        builder.Property(x => x.TargetUrl).HasMaxLength(500);
        builder.Property(x => x.RelatedEntityType).HasMaxLength(80);

        builder.HasOne(x => x.Recipient)
            .WithMany()
            .HasForeignKey(x => x.RecipientUserId)
            .OnDelete(DeleteBehavior.Restrict);
        // Match the User soft-delete filter so a deleted account cannot expose orphaned inbox rows.
        builder.HasQueryFilter(x => !x.IsDeleted && !x.Recipient!.IsDeleted);

        builder.HasIndex(x => new { x.RecipientUserId, x.IsDeleted, x.CreatedAt });
        builder.HasIndex(x => new { x.RecipientUserId, x.IsRead, x.IsDeleted });
    }
}
