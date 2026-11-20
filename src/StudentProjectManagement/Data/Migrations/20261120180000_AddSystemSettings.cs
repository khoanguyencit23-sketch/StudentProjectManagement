using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261120180000_AddSystemSettings")]
public sealed partial class AddSystemSettings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SystemSettings",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SystemName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                UniversityName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                ContactEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                AcademicYear = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                Semester = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                RegistrationStartDate = table.Column<DateOnly>(type: "date", nullable: false),
                RegistrationEndDate = table.Column<DateOnly>(type: "date", nullable: false),
                MinMembers = table.Column<int>(type: "int", nullable: false),
                MaxMembers = table.Column<int>(type: "int", nullable: false),
                ProposalDeadline = table.Column<DateOnly>(type: "date", nullable: false),
                FinalReportDeadline = table.Column<DateOnly>(type: "date", nullable: false),
                EmailNotifications = table.Column<bool>(type: "bit", nullable: false),
                ApplicationNotifications = table.Column<bool>(type: "bit", nullable: false),
                DeadlineReminders = table.Column<bool>(type: "bit", nullable: false),
                SystemAnnouncements = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_SystemSettings", x => x.Id));

        migrationBuilder.InsertData(
            table: "SystemSettings",
            columns: new[]
            {
                "Id", "SystemName", "UniversityName", "ContactEmail", "AcademicYear", "Semester",
                "RegistrationStartDate", "RegistrationEndDate", "MinMembers", "MaxMembers",
                "ProposalDeadline", "FinalReportDeadline", "EmailNotifications", "ApplicationNotifications",
                "DeadlineReminders", "SystemAnnouncements", "CreatedAt", "CreatedBy",
                "UpdatedAt", "UpdatedBy", "IsDeleted"
            },
            values: new object[]
            {
                Guid.Parse("00000000-0000-0000-0000-000000000001"),
                "Capstone Project Management System",
                "Eastern International University",
                "cpms@eiu.edu.vn",
                "2026-2027",
                "Fall 2026",
                new DateOnly(2026, 11, 20),
                new DateOnly(2026, 12, 20),
                2,
                4,
                new DateOnly(2026, 12, 25),
                new DateOnly(2027, 5, 30),
                true,
                true,
                true,
                false,
                new DateTimeOffset(2026, 11, 20, 0, 0, 0, TimeSpan.Zero),
                null,
                null,
                null,
                false
            });

    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "SystemSettings");
    }
}
