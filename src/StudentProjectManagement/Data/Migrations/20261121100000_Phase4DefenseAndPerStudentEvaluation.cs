using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261121100000_Phase4DefenseAndPerStudentEvaluation")]
public sealed partial class Phase4DefenseAndPerStudentEvaluation : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "EndTime", table: "DefenseSlots", type: "datetimeoffset", nullable: true);
        migrationBuilder.Sql("UPDATE [DefenseSlots] SET [EndTime] = DATEADD(MINUTE, 20, [ScheduledTime]) WHERE [EndTime] IS NULL;");
        migrationBuilder.AlterColumn<DateTimeOffset>(
            name: "EndTime", table: "DefenseSlots", type: "datetimeoffset", nullable: false,
            oldClrType: typeof(DateTimeOffset), oldType: "datetimeoffset", oldNullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "StudentId", table: "Grades", type: "uniqueidentifier", nullable: true);
        migrationBuilder.AddColumn<bool>(
            name: "IsSystemGenerated", table: "Grades", type: "bit", nullable: false, defaultValue: false);
        migrationBuilder.Sql(@"
UPDATE g
SET g.StudentId = tr.StudentId
FROM Grades g
INNER JOIN TopicRegistrations tr ON tr.Id = g.TopicRegistrationId
WHERE g.StudentId IS NULL;
");
        migrationBuilder.AlterColumn<Guid>(
            name: "StudentId", table: "Grades", type: "uniqueidentifier", nullable: false,
            oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);

        migrationBuilder.Sql(@"
-- Normalize canonical evaluator role casing before enforcing one active grade per student/role.
UPDATE Grades
SET EvaluationType = CASE UPPER(EvaluationType)
    WHEN N'SUPERVISOR' THEN N'Supervisor'
    WHEN N'CHAIRMAN' THEN N'Chairman'
    WHEN N'REVIEWER' THEN N'Reviewer'
    ELSE EvaluationType
END
WHERE UPPER(EvaluationType) IN (N'SUPERVISOR', N'CHAIRMAN', N'REVIEWER');

-- Preserve historical duplicate canonical-role evaluations, but move extras out of the active
-- role set so they cannot be mistaken for one of the three official evaluations after upgrade.
;WITH RankedCanonicalGrades AS
(
    SELECT g.Id,
           ROW_NUMBER() OVER
           (
               PARTITION BY g.TopicRegistrationId, g.StudentId, g.EvaluationType
               ORDER BY
                   CASE WHEN g.EvaluationType = N'Supervisor' AND g.GradedBy = t.SupervisorId THEN 0 ELSE 1 END,
                   g.CreatedAt,
                   g.Id
           ) AS RoleRank
    FROM Grades g
    LEFT JOIN TopicRegistrations tr ON tr.Id = g.TopicRegistrationId
    LEFT JOIN Topics t ON t.Id = tr.TopicId
    WHERE g.IsDeleted = 0 AND g.EvaluationType IN (N'Supervisor', N'Chairman', N'Reviewer')
)
UPDATE g
SET g.EvaluationType = N'Legacy_' + REPLACE(CONVERT(nvarchar(36), g.Id), N'-', N'')
FROM Grades g
INNER JOIN RankedCanonicalGrades ranked ON ranked.Id = g.Id
WHERE ranked.RoleRank > 1;

-- Convert legacy 0-10 totals to the new 0-100 evaluation scale.
UPDATE Grades SET TotalScore = TotalScore * 10 WHERE TotalScore >= 0 AND TotalScore <= 10;
");

        migrationBuilder.CreateTable(
            name: "StudentDefenseResults",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DefenseSlotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TopicRegistrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AttendanceStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                ResultStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                FinalScore = table.Column<double>(type: "float", nullable: true),
                IsFinalLocked = table.Column<bool>(type: "bit", nullable: false),
                FinalLockedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                FinalLockedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudentDefenseResults", x => x.Id);
                table.ForeignKey("FK_StudentDefenseResults_DefenseSlots_DefenseSlotId", x => x.DefenseSlotId,
                    "DefenseSlots", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_StudentDefenseResults_TopicRegistrations_TopicRegistrationId", x => x.TopicRegistrationId,
                    "TopicRegistrations", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_StudentDefenseResults_Users_StudentId", x => x.StudentId,
                    "Users", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_StudentDefenseResults_Users_FinalLockedBy", x => x.FinalLockedBy,
                    "Users", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_Grades_StudentId", "Grades", "StudentId");
        migrationBuilder.CreateIndex("IX_Grades_TopicRegistrationId_StudentId_EvaluationType", "Grades",
            new[] { "TopicRegistrationId", "StudentId", "EvaluationType" }, unique: true,
            filter: "[IsDeleted] = 0 AND [EvaluationType] IN (N'Supervisor', N'Chairman', N'Reviewer')");
        migrationBuilder.CreateIndex("IX_StudentDefenseResults_DefenseSlotId_StudentId", "StudentDefenseResults",
            new[] { "DefenseSlotId", "StudentId" }, unique: true);
        migrationBuilder.CreateIndex("IX_StudentDefenseResults_FinalLockedBy", "StudentDefenseResults", "FinalLockedBy");
        migrationBuilder.CreateIndex("IX_StudentDefenseResults_StudentId", "StudentDefenseResults", "StudentId");
        migrationBuilder.CreateIndex("IX_StudentDefenseResults_TopicRegistrationId_StudentId", "StudentDefenseResults",
            new[] { "TopicRegistrationId", "StudentId" });

        migrationBuilder.AddForeignKey(
            name: "FK_Grades_Users_StudentId", table: "Grades", column: "StudentId",
            principalTable: "Users", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

        // Backfill per-student records for legacy scheduled defenses as well as group registrations.
        migrationBuilder.Sql(@"
;WITH Participants AS
(
    SELECT ds.Id AS DefenseSlotId, tr.Id AS TopicRegistrationId, gm.StudentId
    FROM DefenseSlots ds
    INNER JOIN TopicRegistrations tr ON tr.Id = ds.TopicRegistrationId
    INNER JOIN GroupMembers gm ON gm.GroupId = tr.GroupId AND gm.IsDeleted = 0
    WHERE tr.GroupId IS NOT NULL
    UNION
    SELECT ds.Id, tr.Id, sg.LeaderId
    FROM DefenseSlots ds
    INNER JOIN TopicRegistrations tr ON tr.Id = ds.TopicRegistrationId
    INNER JOIN StudentGroups sg ON sg.Id = tr.GroupId AND sg.IsDeleted = 0
    WHERE tr.GroupId IS NOT NULL
    UNION
    SELECT ds.Id, tr.Id, tr.StudentId
    FROM DefenseSlots ds
    INNER JOIN TopicRegistrations tr ON tr.Id = ds.TopicRegistrationId
    WHERE tr.GroupId IS NULL
)
INSERT INTO StudentDefenseResults
    (Id, DefenseSlotId, TopicRegistrationId, StudentId, AttendanceStatus, ResultStatus,
     FinalScore, IsFinalLocked, FinalLockedBy, FinalLockedAt, CreatedAt, CreatedBy, UpdatedAt, UpdatedBy, IsDeleted)
SELECT NEWID(), p.DefenseSlotId, p.TopicRegistrationId, p.StudentId, N'Pending', N'Pending',
       NULL, 0, NULL, NULL, SYSDATETIMEOFFSET(), NULL, NULL, NULL, 0
FROM Participants p
WHERE NOT EXISTS
    (SELECT 1 FROM StudentDefenseResults r
     WHERE r.DefenseSlotId = p.DefenseSlotId AND r.StudentId = p.StudentId);
");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "StudentDefenseResults");
        // Restore legacy 0-10 storage if this migration is rolled back.
        migrationBuilder.Sql("UPDATE Grades SET TotalScore = TotalScore / 10.0 WHERE TotalScore >= 0 AND TotalScore <= 100;");
        migrationBuilder.DropForeignKey(name: "FK_Grades_Users_StudentId", table: "Grades");
        migrationBuilder.DropIndex(name: "IX_Grades_StudentId", table: "Grades");
        migrationBuilder.DropIndex(name: "IX_Grades_TopicRegistrationId_StudentId_EvaluationType", table: "Grades");
        migrationBuilder.DropColumn(name: "StudentId", table: "Grades");
        migrationBuilder.DropColumn(name: "IsSystemGenerated", table: "Grades");
        migrationBuilder.DropColumn(name: "EndTime", table: "DefenseSlots");
    }
}
