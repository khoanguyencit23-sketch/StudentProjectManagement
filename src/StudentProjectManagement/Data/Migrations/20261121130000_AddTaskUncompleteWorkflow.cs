using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261121130000_AddTaskUncompleteWorkflow")]
public sealed partial class AddTaskUncompleteWorkflow : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "UncompleteReason",
            table: "ProjectTasks",
            type: "nvarchar(1000)",
            maxLength: 1000,
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "UncompleteReason",
            table: "ProjectTasks");
    }
}
