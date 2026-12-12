using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261121080000_AddAuthenticationLockoutFields")]
public sealed partial class AddAuthenticationLockoutFields : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "FailedLoginAttempts", table: "Users", type: "int", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<DateTimeOffset>(name: "LoginLockedUntil", table: "Users", type: "datetimeoffset", nullable: true);
        migrationBuilder.AddColumn<DateTimeOffset>(name: "LockedUntil", table: "OneTimePasswords", type: "datetimeoffset", nullable: true);
        migrationBuilder.CreateIndex(name: "IX_Users_LoginLockedUntil", table: "Users", column: "LoginLockedUntil");
        migrationBuilder.CreateIndex(name: "IX_OneTimePasswords_LockedUntil", table: "OneTimePasswords", column: "LockedUntil");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Users_LoginLockedUntil", table: "Users");
        migrationBuilder.DropIndex(name: "IX_OneTimePasswords_LockedUntil", table: "OneTimePasswords");
        migrationBuilder.DropColumn(name: "FailedLoginAttempts", table: "Users");
        migrationBuilder.DropColumn(name: "LoginLockedUntil", table: "Users");
        migrationBuilder.DropColumn(name: "LockedUntil", table: "OneTimePasswords");
    }
}
