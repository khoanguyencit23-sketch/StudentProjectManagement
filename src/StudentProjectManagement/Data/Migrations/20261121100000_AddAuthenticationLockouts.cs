using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261121100000_AddAuthenticationLockouts")]
public sealed partial class AddAuthenticationLockouts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "PasswordLoginFailedAttempts",
            table: "Users",
            type: "int",
            nullable: false,
            defaultValue: 0);
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "PasswordLoginLockedUntil",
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
        migrationBuilder.DropColumn(name: "PasswordLoginFailedAttempts", table: "Users");
        migrationBuilder.DropColumn(name: "PasswordLoginLockedUntil", table: "Users");
        migrationBuilder.DropColumn(name: "LockedUntil", table: "OneTimePasswords");
    }
}
