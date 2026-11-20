using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261121140000_AddDefenseSlotEndTime")]
public partial class AddDefenseSlotEndTime : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "EndTime",
            table: "DefenseSlots",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.Sql("UPDATE [DefenseSlots] SET [EndTime] = DATEADD(minute, 20, [ScheduledTime]) WHERE [EndTime] IS NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "EndTime", table: "DefenseSlots");
    }
}