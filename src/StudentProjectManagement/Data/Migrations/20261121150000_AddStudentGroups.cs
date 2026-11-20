using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261121150000_AddStudentGroups")]
public partial class AddStudentGroups : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "StudentGroups",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                LeaderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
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
                InvitedByStudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                MemberRole = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                InvitationStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                InvitedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                RespondedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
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
                table.ForeignKey("FK_GroupMembers_Users_InvitedByStudentId", x => x.InvitedByStudentId,
                    "Users", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_StudentGroups_LeaderId", "StudentGroups", "LeaderId");
        migrationBuilder.CreateIndex("IX_GroupMembers_GroupId_StudentId", "GroupMembers",
            new[] { "GroupId", "StudentId" }, unique: true, filter: "[IsDeleted] = 0");
        migrationBuilder.CreateIndex("IX_GroupMembers_StudentId", "GroupMembers", "StudentId",
            unique: true, filter: "[InvitationStatus] = 'Joined' AND [IsDeleted] = 0");
        migrationBuilder.CreateIndex("IX_GroupMembers_StudentId_InvitationStatus", "GroupMembers",
            new[] { "StudentId", "InvitationStatus" });
        migrationBuilder.CreateIndex("IX_GroupMembers_InvitedByStudentId", "GroupMembers", "InvitedByStudentId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("GroupMembers");
        migrationBuilder.DropTable("StudentGroups");
    }
}
