using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentProjectManagement.Domain.Entities;

namespace StudentProjectManagement.Infrastructure.Persistence.Configurations;

public class GradeConfiguration : IEntityTypeConfiguration<Grade>
{
    public void Configure(EntityTypeBuilder<Grade> builder)
    {
        builder.HasMany(g => g.GradeDetails)
               .WithOne(gd => gd.Grade)
               .HasForeignKey(gd => gd.GradeId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(g => g.Student).WithMany().HasForeignKey(g => g.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(g => g.Evaluator).WithMany().HasForeignKey(g => g.EvaluatorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(g => g.Topic).WithMany().HasForeignKey(g => g.TopicId).OnDelete(DeleteBehavior.Restrict);
    }
}
