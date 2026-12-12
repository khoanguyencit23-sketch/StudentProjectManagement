using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentProjectManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateGradingAndDefense : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EvaluationType",
                table: "Grades",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Supervisor");

            migrationBuilder.AddColumn<bool>(
                name: "IsLocked",
                table: "Grades",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EvaluationType",
                table: "Grades");

            migrationBuilder.DropColumn(
                name: "IsLocked",
                table: "Grades");
        }
    }
}
