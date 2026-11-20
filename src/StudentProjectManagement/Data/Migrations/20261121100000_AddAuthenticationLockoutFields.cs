using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261121100000_AddAuthenticationLockoutFields")]
public partial class AddAuthenticationLockoutFields : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "FailedLoginAttempts",
            table: "Users",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "LoginLockedUntil",
            table: "Users",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "LockedUntil",
            table: "OneTimePasswords",
            type: "datetimeoffset",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "LockedUntil", table: "OneTimePasswords");
        migrationBuilder.DropColumn(name: "LoginLockedUntil", table: "Users");
        migrationBuilder.DropColumn(name: "FailedLoginAttempts", table: "Users");
    }
}