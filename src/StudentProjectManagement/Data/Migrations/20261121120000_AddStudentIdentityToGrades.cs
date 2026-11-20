using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261121120000_AddStudentIdentityToGrades")]
public sealed partial class AddStudentIdentityToGrades : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "StudentId",
            table: "Grades",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.Sql(@"
            UPDATE g
            SET StudentId = tr.StudentId
            FROM Grades AS g
            INNER JOIN TopicRegistrations AS tr ON tr.Id = g.TopicRegistrationId
            WHERE g.StudentId IS NULL;
        ");

        migrationBuilder.AlterColumn<Guid>(
            name: "StudentId",
            table: "Grades",
            type: "uniqueidentifier",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uniqueidentifier",
            oldNullable: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Grades_Users_StudentId",
            table: "Grades",
            column: "StudentId",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.CreateIndex(
            name: "IX_Grades_TopicRegistrationId_StudentId_GradedBy",
            table: "Grades",
            columns: new[] { "TopicRegistrationId", "StudentId", "GradedBy" },
            unique: true,
            filter: "[IsDeleted] = 0");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Grades_TopicRegistrationId_StudentId_GradedBy",
            table: "Grades");
        migrationBuilder.DropForeignKey(
            name: "FK_Grades_Users_StudentId",
            table: "Grades");
        migrationBuilder.DropColumn(name: "StudentId", table: "Grades");
    }
}
