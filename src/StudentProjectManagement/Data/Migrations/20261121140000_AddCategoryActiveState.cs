using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261121140000_AddCategoryActiveState")]
public sealed partial class AddCategoryActiveState : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsActive",
            table: "Categories",
            type: "bit",
            nullable: false,
            defaultValue: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "IsActive",
            table: "Categories");
    }
}
