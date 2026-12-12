using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentProjectManagement.Models;

namespace StudentProjectManagement.Data.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
        builder.Property(x => x.NormalizedEmail).HasMaxLength(256).IsRequired();
        builder.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired(false);

        builder.Property(x => x.EmailVerificationStatus)
            .HasConversion<string>().HasMaxLength(30)
            .HasDefaultValue(EmailVerificationStatus.Verified)
            .HasSentinel((EmailVerificationStatus)0);
        builder.Property(x => x.ApprovalStatus)
            .HasConversion<string>().HasMaxLength(30)
            .HasDefaultValue(ApprovalStatus.Approved)
            .HasSentinel((ApprovalStatus)0);
        builder.Property(x => x.AccountStatus)
            .HasConversion<string>().HasMaxLength(30)
            .HasDefaultValue(AccountStatus.Active)
            .HasSentinel((AccountStatus)0);
        builder.Property(x => x.RequestedRole).HasMaxLength(50);
        builder.Property(x => x.RejectionReason).HasMaxLength(1000);
        builder.Property(x => x.RefreshTokenHash).HasMaxLength(64);
        builder.Property(x => x.FailedLoginAttempts).HasDefaultValue(0);
        builder.Property(x => x.TokenVersion).HasDefaultValueSql("NEWID()");

        // Keep email unique among active accounts, but allow a previously soft-deleted
        // account to register again with the same institutional email.
        builder.HasIndex(x => x.NormalizedEmail)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.UniversityId, x.ApprovalStatus });
        builder.HasIndex(x => x.AccountStatus);
        builder.HasIndex(x => x.LoginLockedUntil);
        builder.HasIndex(x => x.ApprovedByUserId);

        builder.HasOne(x => x.ApprovedByUser)
            .WithMany()
            .HasForeignKey(x => x.ApprovedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.University)
            .WithMany(x => x.Users)
            .HasForeignKey(x => x.UniversityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public sealed class UniversityConfiguration : IEntityTypeConfiguration<University>
{
    public void Configure(EntityTypeBuilder<University> builder)
    {
        builder.ToTable("Universities");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.HasIndex(x => x.Name);
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public sealed class UniversityEmailDomainConfiguration : IEntityTypeConfiguration<UniversityEmailDomain>
{
    public void Configure(EntityTypeBuilder<UniversityEmailDomain> builder)
    {
        builder.ToTable("UniversityEmailDomains");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Domain).HasMaxLength(255).IsRequired();
        builder.Property(x => x.NormalizedDomain).HasMaxLength(255).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.HasIndex(x => x.NormalizedDomain).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => x.UniversityId);
        builder.HasOne(x => x.University)
            .WithMany(x => x.EmailDomains)
            .HasForeignKey(x => x.UniversityId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public sealed class OneTimePasswordConfiguration : IEntityTypeConfiguration<OneTimePassword>
{
    public void Configure(EntityTypeBuilder<OneTimePassword> builder)
    {
        builder.ToTable("OneTimePasswords");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
        builder.Property(x => x.NormalizedEmail).HasMaxLength(256).IsRequired();
        builder.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(50).IsRequired();
        builder.Property(x => x.CodeHash).HasMaxLength(256).IsRequired();
        builder.Property(x => x.FailedAttempts).HasDefaultValue(0);
        builder.Property(x => x.MaxAttempts).HasDefaultValue(5);
        builder.HasIndex(x => x.LockedUntil);
        builder.HasIndex(x => new { x.NormalizedEmail, x.Purpose });
        builder.HasIndex(x => x.ExpiresAt);
        builder.HasIndex(x => x.UserId);
        builder.HasOne(x => x.User)
            .WithMany(x => x.OneTimePasswords)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.University)
            .WithMany()
            .HasForeignKey(x => x.UniversityId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public sealed class UserExternalLoginConfiguration : IEntityTypeConfiguration<UserExternalLogin>
{
    public void Configure(EntityTypeBuilder<UserExternalLogin> builder)
    {
        builder.ToTable("UserExternalLogins");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Provider).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ProviderSubject).HasMaxLength(255).IsRequired();
        builder.Property(x => x.ProviderEmail).HasMaxLength(256).IsRequired();
        builder.HasIndex(x => new { x.Provider, x.ProviderSubject }).IsUnique();
        builder.HasIndex(x => x.UserId);
        builder.HasOne(x => x.User)
            .WithMany(x => x.ExternalLogins)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public sealed class AccountApprovalHistoryConfiguration : IEntityTypeConfiguration<AccountApprovalHistory>
{
    public void Configure(EntityTypeBuilder<AccountApprovalHistory> builder)
    {
        builder.ToTable("AccountApprovalHistories");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Action).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.PreviousApprovalStatus).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.NewApprovalStatus).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.PreviousRole).HasMaxLength(50);
        builder.Property(x => x.NewRole).HasMaxLength(50);
        builder.Property(x => x.RequestedRole).HasMaxLength(50);
        builder.Property(x => x.RejectionReason).HasMaxLength(1000);
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.HasIndex(x => new { x.UserId, x.CreatedAt });
        builder.HasIndex(x => x.ActorUserId);
        builder.HasOne(x => x.User)
            .WithMany(x => x.ApprovalHistory)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ActorUser)
            .WithMany()
            .HasForeignKey(x => x.ActorUserId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Action).HasMaxLength(100).IsRequired();
        builder.Property(x => x.EntityName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.BeforeData).HasColumnType("nvarchar(max)");
        builder.Property(x => x.AfterData).HasColumnType("nvarchar(max)");
        builder.Property(x => x.IpAddress).HasMaxLength(64);
        builder.Property(x => x.UserAgent).HasMaxLength(512);
        builder.HasIndex(x => new { x.EntityName, x.EntityId, x.CreatedAt });
        builder.HasIndex(x => new { x.ActorUserId, x.CreatedAt });
        builder.HasOne(x => x.ActorUser)
            .WithMany()
            .HasForeignKey(x => x.ActorUserId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
