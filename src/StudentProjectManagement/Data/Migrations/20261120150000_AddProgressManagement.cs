using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261120150000_AddProgressManagement")]
public partial class AddProgressManagement : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "Status", table: "Milestones", type: "int", nullable: false, defaultValue: 0);

        migrationBuilder.CreateTable(name: "ProjectTasks", columns: table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            MilestoneId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            Title = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
            Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
            Deadline = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            Status = table.Column<int>(type: "int", nullable: false),
            CompletionPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
            Result = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
            EvidenceUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
            BlockedReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
            RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
            UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            IsDeleted = table.Column<bool>(type: "bit", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_ProjectTasks", x => x.Id);
            table.ForeignKey("FK_ProjectTasks_Milestones_MilestoneId", x => x.MilestoneId, "Milestones", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateTable(name: "TaskAssignees", columns: table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            TaskId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            IsMainAssignee = table.Column<bool>(type: "bit", nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
            UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            IsDeleted = table.Column<bool>(type: "bit", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_TaskAssignees", x => x.Id);
            table.ForeignKey("FK_TaskAssignees_ProjectTasks_TaskId", x => x.TaskId, "ProjectTasks", "Id", onDelete: ReferentialAction.Restrict);
            table.ForeignKey("FK_TaskAssignees_Users_StudentId", x => x.StudentId, "Users", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateTable(name: "ProgressHistories", columns: table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            TaskId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            Action = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            PreviousValue = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
            NewValue = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
            CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
            UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            IsDeleted = table.Column<bool>(type: "bit", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_ProgressHistories", x => x.Id);
            table.ForeignKey("FK_ProgressHistories_ProjectTasks_TaskId", x => x.TaskId, "ProjectTasks", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateTable(name: "TaskFeedbacks", columns: table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            TaskId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            Content = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
            UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            IsDeleted = table.Column<bool>(type: "bit", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_TaskFeedbacks", x => x.Id);
            table.ForeignKey("FK_TaskFeedbacks_ProjectTasks_TaskId", x => x.TaskId, "ProjectTasks", "Id", onDelete: ReferentialAction.Restrict);
        });

        migrationBuilder.CreateIndex(name: "IX_ProjectTasks_MilestoneId", table: "ProjectTasks", column: "MilestoneId");
        migrationBuilder.CreateIndex(name: "IX_TaskAssignees_TaskId_StudentId", table: "TaskAssignees", columns: new[] { "TaskId", "StudentId" }, unique: true, filter: "[IsDeleted] = 0");
        migrationBuilder.CreateIndex(name: "IX_TaskAssignees_StudentId", table: "TaskAssignees", column: "StudentId");
        migrationBuilder.CreateIndex(name: "IX_ProgressHistories_TaskId", table: "ProgressHistories", column: "TaskId");
        migrationBuilder.CreateIndex(name: "IX_TaskFeedbacks_TaskId", table: "TaskFeedbacks", column: "TaskId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("TaskFeedbacks");
        migrationBuilder.DropTable("ProgressHistories");
        migrationBuilder.DropTable("TaskAssignees");
        migrationBuilder.DropTable("ProjectTasks");
        migrationBuilder.DropColumn(name: "Status", table: "Milestones");
    }
}
