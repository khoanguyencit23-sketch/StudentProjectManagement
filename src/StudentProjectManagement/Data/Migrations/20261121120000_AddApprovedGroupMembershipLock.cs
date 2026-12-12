using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StudentProjectManagement.Data;

#nullable disable

namespace StudentProjectManagement.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261121120000_AddApprovedGroupMembershipLock")]
public sealed class AddApprovedGroupMembershipLock : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsLocked",
            table: "StudentGroups",
            type: "bit",
            nullable: false,
            defaultValue: false);

        // Backfill the group foreign key for legacy registrations when their submitting
        // student is now a member of exactly one active group. This is required so
        // Progress/Defense can resolve every member of the registered group.
        migrationBuilder.Sql("""
            ;WITH [ActiveMemberships] AS (
                SELECT DISTINCT [StudentId], [GroupId]
                FROM [GroupMembers]
                WHERE [IsDeleted] = 0
            ),
            [UniqueMembership] AS (
                SELECT [Membership].[StudentId], [Membership].[GroupId]
                FROM [ActiveMemberships] AS [Membership]
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM [ActiveMemberships] AS [OtherMembership]
                    WHERE [OtherMembership].[StudentId] = [Membership].[StudentId]
                      AND [OtherMembership].[GroupId] <> [Membership].[GroupId]
                )
            )
            UPDATE [Registration]
            SET [GroupId] = [Membership].[GroupId]
            FROM [TopicRegistrations] AS [Registration]
            INNER JOIN [UniqueMembership] AS [Membership]
                ON [Membership].[StudentId] = [Registration].[StudentId]
            WHERE [Registration].[GroupId] IS NULL
              AND [Registration].[IsDeleted] = 0
              AND [Registration].[Status] IN (0, 1);
            """);

        migrationBuilder.Sql("""
            UPDATE [StudentGroups]
            SET [IsLocked] = 1
            WHERE EXISTS (
                SELECT 1
                FROM [TopicRegistrations] AS [Registration]
                WHERE [Registration].[GroupId] = [StudentGroups].[Id]
                  AND [Registration].[Status] = 1
                  AND [Registration].[IsDeleted] = 0
            );
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "IsLocked", table: "StudentGroups");
    }
}
