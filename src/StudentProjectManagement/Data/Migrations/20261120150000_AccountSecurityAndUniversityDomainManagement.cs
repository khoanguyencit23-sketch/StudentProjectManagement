using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261120150000_AccountSecurityAndUniversityDomainManagement")]
public sealed partial class AccountSecurityAndUniversityDomainManagement : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "TokenVersion",
            table: "Users",
            type: "uniqueidentifier",
            nullable: false,
            defaultValueSql: "NEWID()");

        migrationBuilder.DropIndex(
            name: "IX_UniversityEmailDomains_NormalizedDomain",
            table: "UniversityEmailDomains");

        migrationBuilder.CreateIndex(
            name: "IX_UniversityEmailDomains_NormalizedDomain",
            table: "UniversityEmailDomains",
            column: "NormalizedDomain",
            unique: true,
            filter: "[IsDeleted] = 0");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_UniversityEmailDomains_NormalizedDomain",
            table: "UniversityEmailDomains");

        migrationBuilder.CreateIndex(
            name: "IX_UniversityEmailDomains_NormalizedDomain",
            table: "UniversityEmailDomains",
            column: "NormalizedDomain",
            unique: true);

        migrationBuilder.DropColumn(
            name: "TokenVersion",
            table: "Users");
    }
}
