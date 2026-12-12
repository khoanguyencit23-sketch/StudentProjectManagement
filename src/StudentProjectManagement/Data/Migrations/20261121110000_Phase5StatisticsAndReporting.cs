using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261121110000_Phase5StatisticsAndReporting")]
public sealed partial class Phase5StatisticsAndReporting : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AcademicPeriods",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AcademicYear = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                Semester = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_AcademicPeriods", x => x.Id));

        migrationBuilder.CreateTable(
            name: "ReportExportHistories",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                GeneratedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Format = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                ContentType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                FiltersJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                FileContent = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReportExportHistories", x => x.Id);
                table.ForeignKey(
                    name: "FK_ReportExportHistories_Users_GeneratedByUserId",
                    column: x => x.GeneratedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AcademicPeriods_AcademicYear_Semester",
            table: "AcademicPeriods",
            columns: new[] { "AcademicYear", "Semester" },
            unique: true,
            filter: "[IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_AcademicPeriods_IsActive",
            table: "AcademicPeriods",
            column: "IsActive",
            unique: true,
            filter: "[IsActive] = 1 AND [IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_ReportExportHistories_CreatedAt",
            table: "ReportExportHistories",
            column: "CreatedAt");
        migrationBuilder.CreateIndex(
            name: "IX_ReportExportHistories_GeneratedByUserId",
            table: "ReportExportHistories",
            column: "GeneratedByUserId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ReportExportHistories");
        migrationBuilder.DropTable(name: "AcademicPeriods");
    }
}
