using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Data.Configurations;

public sealed class TopicCategoryConfiguration : IEntityTypeConfiguration<TopicCategory>
{
    public void Configure(EntityTypeBuilder<TopicCategory> builder)
    {
        builder.ToTable("TopicCategories");

        // Khóa chính phức hợp (TopicId, CategoryId)
        builder.HasKey(x => new { x.TopicId, x.CategoryId });

        builder.HasOne(x => x.Topic)
            .WithMany(x => x.TopicCategories)
            .HasForeignKey(x => x.TopicId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Category)
            .WithMany(x => x.TopicCategories)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
