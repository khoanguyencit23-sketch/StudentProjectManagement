using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261119120000_AccountAuthDatabaseFoundation")]
public sealed partial class AccountAuthDatabaseFoundation : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Universities",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
            },
            constraints: table => table.PrimaryKey("PK_Universities", x => x.Id));

        migrationBuilder.CreateTable(
            name: "UniversityEmailDomains",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                UniversityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Domain = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                NormalizedDomain = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UniversityEmailDomains", x => x.Id);
                table.ForeignKey(
                    name: "FK_UniversityEmailDomains_Universities_UniversityId",
                    column: x => x.UniversityId,
                    principalTable: "Universities",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.AlterColumn<string>(
            name: "PasswordHash",
            table: "Users",
            type: "nvarchar(500)",
            maxLength: 500,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "nvarchar(500)",
            oldMaxLength: 500);

        migrationBuilder.AddColumn<string>(
            name: "AccountStatus",
            table: "Users",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "Active");

        migrationBuilder.AddColumn<string>(
            name: "ApprovalStatus",
            table: "Users",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "Approved");

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ApprovedAt",
            table: "Users",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "ApprovedByUserId",
            table: "Users",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "EmailVerificationStatus",
            table: "Users",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "Verified");

        migrationBuilder.AddColumn<string>(
            name: "RejectionReason",
            table: "Users",
            type: "nvarchar(1000)",
            maxLength: 1000,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "RequestedRole",
            table: "Users",
            type: "nvarchar(50)",
            maxLength: 50,
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "UniversityId",
            table: "Users",
            type: "uniqueidentifier",
            nullable: true);

        // Preserve the meaning of the existing IsActive flag before replacing it
        // with the explicit AccountStatus enum column.
        migrationBuilder.Sql("""
            UPDATE [Users]
            SET [AccountStatus] = CASE WHEN [IsActive] = 1 THEN N'Active' ELSE N'Locked' END;
            """);

        migrationBuilder.DropColumn(name: "IsActive", table: "Users");

        migrationBuilder.CreateTable(
            name: "OneTimePasswords",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                UniversityId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                Purpose = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                CodeHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                FailedAttempts = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                MaxAttempts = table.Column<int>(type: "int", nullable: false, defaultValue: 5),
                ResendAvailableAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                ConsumedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                InvalidatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OneTimePasswords", x => x.Id);
                table.ForeignKey("FK_OneTimePasswords_Universities_UniversityId", x => x.UniversityId,
                    "Universities", "Id", onDelete: ReferentialAction.SetNull);
                table.ForeignKey("FK_OneTimePasswords_Users_UserId", x => x.UserId,
                    "Users", "Id", onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "UserExternalLogins",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Provider = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                ProviderSubject = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                ProviderEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                IsEmailVerified = table.Column<bool>(type: "bit", nullable: false),
                LastUsedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserExternalLogins", x => x.Id);
                table.ForeignKey("FK_UserExternalLogins_Users_UserId", x => x.UserId,
                    "Users", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AccountApprovalHistories",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                Action = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                PreviousApprovalStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                NewApprovalStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                PreviousRole = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                NewRole = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                RequestedRole = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                RejectionReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AccountApprovalHistories", x => x.Id);
                table.ForeignKey("FK_AccountApprovalHistories_Users_ActorUserId", x => x.ActorUserId,
                    "Users", "Id", onDelete: ReferentialAction.NoAction);
                table.ForeignKey("FK_AccountApprovalHistories_Users_UserId", x => x.UserId,
                    "Users", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "AuditLogs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                Action = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                EntityName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                BeforeData = table.Column<string>(type: "nvarchar(max)", nullable: true),
                AfterData = table.Column<string>(type: "nvarchar(max)", nullable: true),
                IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                UserAgent = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditLogs", x => x.Id);
                table.ForeignKey("FK_AuditLogs_Users_ActorUserId", x => x.ActorUserId,
                    "Users", "Id", onDelete: ReferentialAction.NoAction);
            });

        migrationBuilder.CreateIndex("IX_Users_UniversityId_ApprovalStatus", "Users",
            new[] { "UniversityId", "ApprovalStatus" });
        migrationBuilder.CreateIndex("IX_Users_AccountStatus", "Users", "AccountStatus");
        migrationBuilder.CreateIndex("IX_Users_ApprovedByUserId", "Users", "ApprovedByUserId");
        migrationBuilder.CreateIndex("IX_UniversityEmailDomains_NormalizedDomain", "UniversityEmailDomains",
            "NormalizedDomain", unique: true);
        migrationBuilder.CreateIndex("IX_UniversityEmailDomains_UniversityId", "UniversityEmailDomains", "UniversityId");
        migrationBuilder.CreateIndex("IX_OneTimePasswords_NormalizedEmail_Purpose", "OneTimePasswords",
            new[] { "NormalizedEmail", "Purpose" });
        migrationBuilder.CreateIndex("IX_OneTimePasswords_ExpiresAt", "OneTimePasswords", "ExpiresAt");
        migrationBuilder.CreateIndex("IX_OneTimePasswords_UserId", "OneTimePasswords", "UserId");
        migrationBuilder.CreateIndex("IX_OneTimePasswords_UniversityId", "OneTimePasswords", "UniversityId");
        migrationBuilder.CreateIndex("IX_UserExternalLogins_UserId", "UserExternalLogins", "UserId");
        migrationBuilder.CreateIndex("IX_UserExternalLogins_Provider_ProviderSubject", "UserExternalLogins",
            new[] { "Provider", "ProviderSubject" }, unique: true);
        migrationBuilder.CreateIndex("IX_AccountApprovalHistories_UserId_CreatedAt", "AccountApprovalHistories",
            new[] { "UserId", "CreatedAt" });
        migrationBuilder.CreateIndex("IX_AccountApprovalHistories_ActorUserId", "AccountApprovalHistories", "ActorUserId");
        migrationBuilder.CreateIndex("IX_AuditLogs_EntityName_EntityId_CreatedAt", "AuditLogs",
            new[] { "EntityName", "EntityId", "CreatedAt" });
        migrationBuilder.CreateIndex("IX_AuditLogs_ActorUserId_CreatedAt", "AuditLogs",
            new[] { "ActorUserId", "CreatedAt" });

        migrationBuilder.AddForeignKey(
            name: "FK_Users_Users_ApprovedByUserId",
            table: "Users",
            column: "ApprovedByUserId",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.NoAction);

        migrationBuilder.AddForeignKey(
            name: "FK_Users_Universities_UniversityId",
            table: "Users",
            column: "UniversityId",
            principalTable: "Universities",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_Users_Universities_UniversityId", table: "Users");
        migrationBuilder.DropForeignKey(name: "FK_Users_Users_ApprovedByUserId", table: "Users");

        migrationBuilder.DropTable(name: "AccountApprovalHistories");
        migrationBuilder.DropTable(name: "AuditLogs");
        migrationBuilder.DropTable(name: "OneTimePasswords");
        migrationBuilder.DropTable(name: "UserExternalLogins");
        migrationBuilder.DropTable(name: "UniversityEmailDomains");
        migrationBuilder.DropTable(name: "Universities");

        migrationBuilder.DropIndex(name: "IX_Users_UniversityId_ApprovalStatus", table: "Users");
        migrationBuilder.DropIndex(name: "IX_Users_AccountStatus", table: "Users");
        migrationBuilder.DropIndex(name: "IX_Users_ApprovedByUserId", table: "Users");

        migrationBuilder.AddColumn<bool>(
            name: "IsActive",
            table: "Users",
            type: "bit",
            nullable: false,
            defaultValue: true);

        migrationBuilder.Sql("""
            UPDATE [Users]
            SET [IsActive] = CASE WHEN [AccountStatus] = N'Active' THEN 1 ELSE 0 END;
            """);

        migrationBuilder.DropColumn(name: "AccountStatus", table: "Users");
        migrationBuilder.DropColumn(name: "ApprovalStatus", table: "Users");
        migrationBuilder.DropColumn(name: "ApprovedAt", table: "Users");
        migrationBuilder.DropColumn(name: "ApprovedByUserId", table: "Users");
        migrationBuilder.DropColumn(name: "EmailVerificationStatus", table: "Users");
        migrationBuilder.DropColumn(name: "RejectionReason", table: "Users");
        migrationBuilder.DropColumn(name: "RequestedRole", table: "Users");
        migrationBuilder.DropColumn(name: "UniversityId", table: "Users");

        migrationBuilder.Sql("""
            UPDATE [Users] SET [PasswordHash] = N'' WHERE [PasswordHash] IS NULL;
            """);

        migrationBuilder.AlterColumn<string>(
            name: "PasswordHash",
            table: "Users",
            type: "nvarchar(500)",
            maxLength: 500,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(500)",
            oldMaxLength: 500,
            oldNullable: true);
    }
}
