using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261121220000_AddSupervisorAssignmentWorkflow")]
public sealed partial class AddSupervisorAssignmentWorkflow : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<Guid>(
            name: "SupervisorId",
            table: "Topics",
            type: "uniqueidentifier",
            nullable: true,
            oldClrType: typeof(Guid),
            oldType: "uniqueidentifier");

        migrationBuilder.CreateTable(
            name: "SupervisorAssignments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                RegistrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                LecturerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AssignedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                AssignedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                AcceptedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                Status = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SupervisorAssignments", x => x.Id);
                table.ForeignKey(
                    name: "FK_SupervisorAssignments_TopicRegistrations_RegistrationId",
                    column: x => x.RegistrationId,
                    principalTable: "TopicRegistrations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_SupervisorAssignments_Users_LecturerId",
                    column: x => x.LecturerId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_SupervisorAssignments_Users_AssignedByUserId",
                    column: x => x.AssignedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_SupervisorAssignments_RegistrationId",
            table: "SupervisorAssignments",
            column: "RegistrationId",
            unique: true,
            filter: "[IsDeleted] = 0 AND [Status] IN (0, 1)");
        migrationBuilder.CreateIndex(
            name: "IX_SupervisorAssignments_LecturerId",
            table: "SupervisorAssignments",
            column: "LecturerId");
        migrationBuilder.CreateIndex(
            name: "IX_SupervisorAssignments_AssignedByUserId",
            table: "SupervisorAssignments",
            column: "AssignedByUserId");

        // Preserve existing approved projects as already accepted assignments. Their historic assigning
        // administrator is unknown, so AssignedByUserId is null for these backfilled rows.
        migrationBuilder.Sql("""
            INSERT INTO [SupervisorAssignments]
                ([Id], [CreatedAt], [CreatedBy], [UpdatedAt], [UpdatedBy], [IsDeleted],
                 [RegistrationId], [LecturerId], [AssignedByUserId], [AssignedAt], [AcceptedAt], [Status])
            SELECT NEWID(), TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'), NULL, NULL, NULL, 0,
                   r.[Id], t.[SupervisorId], NULL, COALESCE(r.[UpdatedAt], r.[CreatedAt]),
                   COALESCE(r.[UpdatedAt], r.[CreatedAt]), 1
            FROM [TopicRegistrations] r
            INNER JOIN [Topics] t ON t.[Id] = r.[TopicId]
            WHERE r.[Status] = 1 AND r.[IsDeleted] = 0 AND t.[SupervisorId] IS NOT NULL
              AND t.[IsStudentProposal] = 0 AND t.[IsLecturerProposal] = 0;

            UPDATE t SET t.[Status] = 4
            FROM [Topics] t
            WHERE EXISTS (
                SELECT 1
                FROM [TopicRegistrations] r
                INNER JOIN [SupervisorAssignments] a ON a.[RegistrationId] = r.[Id]
                WHERE r.[TopicId] = t.[Id] AND r.[Status] = 1 AND r.[IsDeleted] = 0
                  AND a.[Status] = 1 AND a.[IsDeleted] = 0);

            UPDATE g SET g.[IsLocked] = 1
            FROM [StudentGroups] g
            WHERE EXISTS (
                SELECT 1
                FROM [TopicRegistrations] r
                INNER JOIN [SupervisorAssignments] a ON a.[RegistrationId] = r.[Id]
                WHERE r.[GroupId] = g.[Id] AND r.[Status] = 1 AND r.[IsDeleted] = 0
                  AND a.[Status] = 1 AND a.[IsDeleted] = 0);

            UPDATE t SET t.[SupervisorId] = NULL
            FROM [Topics] t
            WHERE t.[IsStudentProposal] = 0 AND t.[IsLecturerProposal] = 0
              AND EXISTS (SELECT 1 FROM [TopicRegistrations] r
                          WHERE r.[TopicId] = t.[Id] AND r.[Status] = 0 AND r.[IsDeleted] = 0)
              AND NOT EXISTS (SELECT 1 FROM [SupervisorAssignments] a
                              INNER JOIN [TopicRegistrations] r ON r.[Id] = a.[RegistrationId]
                              WHERE r.[TopicId] = t.[Id] AND a.[Status] = 1 AND a.[IsDeleted] = 0);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "SupervisorAssignments");

        migrationBuilder.Sql("""
            DECLARE @LecturerId uniqueidentifier = (
                SELECT TOP (1) ur.[UserId]
                FROM [UserRoles] ur INNER JOIN [Roles] r ON r.[Id] = ur.[RoleId]
                WHERE r.[Name] = N'Lecturer' ORDER BY ur.[AssignedAt]);
            UPDATE [Topics] SET [SupervisorId] = @LecturerId WHERE [SupervisorId] IS NULL AND @LecturerId IS NOT NULL;
            """);

        migrationBuilder.AlterColumn<Guid>(
            name: "SupervisorId",
            table: "Topics",
            type: "uniqueidentifier",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uniqueidentifier",
            oldNullable: true);
    }
}
