using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261121090000_AddStudentGroupsAndTopicProposalWorkflow")]
public sealed class AddStudentGroupsAndTopicProposalWorkflow : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsActive", table: "Categories", type: "bit", nullable: false, defaultValue: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsLecturerProposal", table: "Topics", type: "bit", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<Guid>(
            name: "ProposedByLecturerId", table: "Topics", type: "uniqueidentifier", nullable: true);
        migrationBuilder.AddColumn<Guid>(
            name: "ProposedByGroupId", table: "Topics", type: "uniqueidentifier", nullable: true);
        migrationBuilder.AddColumn<string>(
            name: "ProposalUrl", table: "Topics", type: "nvarchar(1000)", maxLength: 1000, nullable: true);
        migrationBuilder.AddColumn<string>(
            name: "ProposalReviewNotes", table: "Topics", type: "nvarchar(1000)", maxLength: 1000, nullable: true);

        migrationBuilder.CreateTable(
            name: "StudentGroups",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                LeaderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudentGroups", x => x.Id);
                table.ForeignKey("FK_StudentGroups_Users_LeaderId", x => x.LeaderId,
                    "Users", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "GroupMembers",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                GroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Role = table.Column<int>(type: "int", nullable: false),
                JoinedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GroupMembers", x => x.Id);
                table.ForeignKey("FK_GroupMembers_StudentGroups_GroupId", x => x.GroupId,
                    "StudentGroups", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_GroupMembers_Users_StudentId", x => x.StudentId,
                    "Users", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "GroupInvitations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                GroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                InvitedStudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                InvitedByStudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                RespondedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GroupInvitations", x => x.Id);
                table.ForeignKey("FK_GroupInvitations_StudentGroups_GroupId", x => x.GroupId,
                    "StudentGroups", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_GroupInvitations_Users_InvitedStudentId", x => x.InvitedStudentId,
                    "Users", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_GroupInvitations_Users_InvitedByStudentId", x => x.InvitedByStudentId,
                    "Users", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.AddColumn<Guid>(
            name: "GroupId", table: "TopicRegistrations", type: "uniqueidentifier", nullable: true);

        migrationBuilder.CreateIndex("IX_Topics_ProposedByLecturerId", "Topics", "ProposedByLecturerId");
        migrationBuilder.CreateIndex("IX_Topics_ProposedByGroupId", "Topics", "ProposedByGroupId");
        migrationBuilder.CreateIndex("IX_TopicRegistrations_GroupId", "TopicRegistrations", "GroupId");
        migrationBuilder.CreateIndex("IX_StudentGroups_LeaderId", "StudentGroups", "LeaderId");
        migrationBuilder.CreateIndex("IX_GroupMembers_GroupId", "GroupMembers", "GroupId");
        migrationBuilder.CreateIndex("IX_GroupMembers_GroupId_StudentId", "GroupMembers", new[] { "GroupId", "StudentId" }, unique: true, filter: "[IsDeleted] = 0");
        migrationBuilder.CreateIndex("IX_GroupMembers_StudentId", "GroupMembers", "StudentId", unique: true, filter: "[IsDeleted] = 0");
        migrationBuilder.CreateIndex("IX_GroupInvitations_GroupId", "GroupInvitations", "GroupId");
        migrationBuilder.CreateIndex("IX_GroupInvitations_InvitedStudentId", "GroupInvitations", "InvitedStudentId");
        migrationBuilder.CreateIndex("IX_GroupInvitations_InvitedByStudentId", "GroupInvitations", "InvitedByStudentId");
        migrationBuilder.CreateIndex("IX_GroupInvitations_InvitedStudentId_Status", "GroupInvitations", new[] { "InvitedStudentId", "Status" });
        migrationBuilder.CreateIndex("IX_GroupInvitations_GroupId_InvitedStudentId_Status", "GroupInvitations", new[] { "GroupId", "InvitedStudentId", "Status" });

        migrationBuilder.AddForeignKey(
            name: "FK_Topics_Users_ProposedByLecturerId", table: "Topics", column: "ProposedByLecturerId",
            principalTable: "Users", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(
            name: "FK_Topics_StudentGroups_ProposedByGroupId", table: "Topics", column: "ProposedByGroupId",
            principalTable: "StudentGroups", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(
            name: "FK_TopicRegistrations_StudentGroups_GroupId", table: "TopicRegistrations", column: "GroupId",
            principalTable: "StudentGroups", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey("FK_Topics_Users_ProposedByLecturerId", "Topics");
        migrationBuilder.DropForeignKey("FK_Topics_StudentGroups_ProposedByGroupId", "Topics");
        migrationBuilder.DropForeignKey("FK_TopicRegistrations_StudentGroups_GroupId", "TopicRegistrations");

        migrationBuilder.DropTable("GroupInvitations");
        migrationBuilder.DropTable("GroupMembers");
        migrationBuilder.DropTable("StudentGroups");

        migrationBuilder.DropIndex("IX_Topics_ProposedByLecturerId", "Topics");
        migrationBuilder.DropIndex("IX_Topics_ProposedByGroupId", "Topics");
        migrationBuilder.DropIndex("IX_TopicRegistrations_GroupId", "TopicRegistrations");
        migrationBuilder.DropColumn("GroupId", "TopicRegistrations");
        migrationBuilder.DropColumn("IsLecturerProposal", "Topics");
        migrationBuilder.DropColumn("ProposedByLecturerId", "Topics");
        migrationBuilder.DropColumn("ProposedByGroupId", "Topics");
        migrationBuilder.DropColumn("ProposalUrl", "Topics");
        migrationBuilder.DropColumn("ProposalReviewNotes", "Topics");
        migrationBuilder.DropColumn("IsActive", "Categories");
    }
}
