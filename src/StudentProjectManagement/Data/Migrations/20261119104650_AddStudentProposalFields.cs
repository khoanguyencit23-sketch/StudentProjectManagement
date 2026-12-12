using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentProjectManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentProposalFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsStudentProposal",
                table: "Topics",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "ProposedByStudentId",
                table: "Topics",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Topics_ProposedByStudentId",
                table: "Topics",
                column: "ProposedByStudentId");

            migrationBuilder.AddForeignKey(
                name: "FK_Topics_Users_ProposedByStudentId",
                table: "Topics",
                column: "ProposedByStudentId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Topics_Users_ProposedByStudentId",
                table: "Topics");

            migrationBuilder.DropIndex(
                name: "IX_Topics_ProposedByStudentId",
                table: "Topics");

            migrationBuilder.DropColumn(
                name: "IsStudentProposal",
                table: "Topics");

            migrationBuilder.DropColumn(
                name: "ProposedByStudentId",
                table: "Topics");
        }
    }
}
