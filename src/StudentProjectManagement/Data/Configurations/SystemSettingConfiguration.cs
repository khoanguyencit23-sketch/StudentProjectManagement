using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Data.Configurations;

public sealed class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> builder)
    {
        builder.ToTable("SystemSettings");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SystemName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.UniversityName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ContactEmail).HasMaxLength(256).IsRequired();
        builder.Property(x => x.AcademicYear).HasMaxLength(9).IsRequired();
        builder.Property(x => x.Semester).HasMaxLength(30).IsRequired();

        builder.Property(x => x.RegistrationStartDate).HasColumnType("date");
        builder.Property(x => x.RegistrationEndDate).HasColumnType("date");
        builder.Property(x => x.ProposalDeadline).HasColumnType("date");
        builder.Property(x => x.FinalReportDeadline).HasColumnType("date");

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
