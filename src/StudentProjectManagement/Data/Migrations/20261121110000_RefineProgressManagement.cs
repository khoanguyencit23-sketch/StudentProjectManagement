using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261121110000_RefineProgressManagement")]
public sealed class RefineProgressManagement : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Normalize the former workflow values to the v1.1 Task status set:
        // ToDo=0, InProgress=1, Completed=2, Uncomplete=3, Blocked=4.
        migrationBuilder.Sql("""
            UPDATE [ProjectTasks]
            SET [Status] = CASE [Status]
                WHEN 2 THEN 1 -- SubmittedForReview -> InProgress
                WHEN 3 THEN 1 -- RevisionRequired -> InProgress
                WHEN 4 THEN 2 -- Completed -> Completed
                WHEN 5 THEN 4 -- Blocked -> Blocked
                WHEN 6 THEN 1 -- legacy persisted Overdue -> InProgress (Overdue is now derived)
                ELSE [Status]
            END;
            """);

        migrationBuilder.AlterColumn<string>(
            name: "PreviousValue",
            table: "ProgressHistories",
            type: "nvarchar(max)",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "nvarchar(4000)",
            oldMaxLength: 4000,
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "NewValue",
            table: "ProgressHistories",
            type: "nvarchar(max)",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "nvarchar(4000)",
            oldMaxLength: 4000,
            oldNullable: true);

        migrationBuilder.AddColumn<string>(
            name: "UncompleteReason",
            table: "ProjectTasks",
            type: "nvarchar(1000)",
            maxLength: 1000,
            nullable: true);

        // Previous versions allowed multiple assignees. Keep one deterministic assignee
        // (prefer the recorded main assignee) before enforcing the v1.1 single-assignee rule.
        migrationBuilder.Sql("""
            ;WITH [RankedAssignees] AS
            (
                SELECT [Id], ROW_NUMBER() OVER
                (
                    PARTITION BY [TaskId]
                    ORDER BY CASE WHEN [IsMainAssignee] = 1 THEN 0 ELSE 1 END, [CreatedAt], [Id]
                ) AS [RowNumber]
                FROM [TaskAssignees]
                WHERE [IsDeleted] = 0
            )
            UPDATE [TaskAssignees]
            SET [IsDeleted] = 1, [UpdatedAt] = SYSUTCDATETIME()
            FROM [TaskAssignees] AS [Assignee]
            INNER JOIN [RankedAssignees] AS [Ranked] ON [Ranked].[Id] = [Assignee].[Id]
            WHERE [Ranked].[RowNumber] > 1;

            -- Existing assigned ToDo tasks were already taken by a member; align their
            -- status with the Version 1.1 definition of an assigned/in-progress task.
            UPDATE [ProjectTasks]
            SET [Status] = 1
            WHERE [Status] = 0
              AND EXISTS (
                  SELECT 1 FROM [TaskAssignees] AS [Assignee]
                  WHERE [Assignee].[TaskId] = [ProjectTasks].[Id] AND [Assignee].[IsDeleted] = 0
              );
            """);

        migrationBuilder.CreateIndex(
            name: "IX_TaskAssignees_TaskId",
            table: "TaskAssignees",
            column: "TaskId",
            unique: true,
            filter: "[IsDeleted] = 0");

        migrationBuilder.AlterColumn<Guid>(
            name: "TaskId",
            table: "ProgressHistories",
            type: "uniqueidentifier",
            nullable: true,
            oldClrType: typeof(Guid),
            oldType: "uniqueidentifier");

        migrationBuilder.AddColumn<Guid>(
            name: "MilestoneId",
            table: "ProgressHistories",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_ProgressHistories_MilestoneId",
            table: "ProgressHistories",
            column: "MilestoneId");

        migrationBuilder.AddForeignKey(
            name: "FK_ProgressHistories_Milestones_MilestoneId",
            table: "ProgressHistories",
            column: "MilestoneId",
            principalTable: "Milestones",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddCheckConstraint(
            name: "CK_ProgressHistories_TaskOrMilestone",
            table: "ProgressHistories",
            sql: "([TaskId] IS NOT NULL AND [MilestoneId] IS NULL) OR ([TaskId] IS NULL AND [MilestoneId] IS NOT NULL)");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [ProjectTasks]
            SET [Status] = CASE [Status]
                WHEN 2 THEN 4 -- Version 1.1 Completed -> legacy Completed
                WHEN 3 THEN 3 -- Version 1.1 Uncomplete -> legacy RevisionRequired
                WHEN 4 THEN 5 -- Version 1.1 Blocked -> legacy Blocked
                ELSE [Status]
            END;
            """);

        migrationBuilder.DropCheckConstraint(
            name: "CK_ProgressHistories_TaskOrMilestone",
            table: "ProgressHistories");

        migrationBuilder.DropForeignKey(
            name: "FK_ProgressHistories_Milestones_MilestoneId",
            table: "ProgressHistories");

        migrationBuilder.DropIndex(name: "IX_ProgressHistories_MilestoneId", table: "ProgressHistories");
        // Milestone-only history rows cannot be represented by the previous schema.
        // They are removed only when rolling back this feature migration.
        migrationBuilder.Sql("DELETE FROM [ProgressHistories] WHERE [MilestoneId] IS NOT NULL;");
        migrationBuilder.DropColumn(name: "MilestoneId", table: "ProgressHistories");
        migrationBuilder.AlterColumn<Guid>(
            name: "TaskId",
            table: "ProgressHistories",
            type: "uniqueidentifier",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uniqueidentifier",
            oldNullable: true);
        migrationBuilder.DropIndex(name: "IX_TaskAssignees_TaskId", table: "TaskAssignees");
        migrationBuilder.DropColumn(name: "UncompleteReason", table: "ProjectTasks");
        migrationBuilder.AlterColumn<string>(
            name: "PreviousValue",
            table: "ProgressHistories",
            type: "nvarchar(4000)",
            maxLength: 4000,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "nvarchar(max)",
            oldNullable: true);
        migrationBuilder.AlterColumn<string>(
            name: "NewValue",
            table: "ProgressHistories",
            type: "nvarchar(4000)",
            maxLength: 4000,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "nvarchar(max)",
            oldNullable: true);
    }
}
