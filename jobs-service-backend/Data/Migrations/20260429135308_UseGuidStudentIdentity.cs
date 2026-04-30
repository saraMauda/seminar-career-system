using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace jobs_service_backend.Migrations
{
    /// <inheritdoc />
    public partial class UseGuidStudentIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM [Applications];");
            migrationBuilder.Sql("DELETE FROM [PrivateJobInvitations];");

            migrationBuilder.DropIndex(
                name: "IX_Applications_JobId_StudentId",
                table: "Applications");

            migrationBuilder.DropColumn(
                name: "StudentId",
                table: "PrivateJobInvitations");

            migrationBuilder.DropColumn(
                name: "StudentId",
                table: "Applications");

            migrationBuilder.AddColumn<Guid>(
                name: "StudentId",
                table: "PrivateJobInvitations",
                type: "uniqueidentifier",
                nullable: false);

            migrationBuilder.AddColumn<Guid>(
                name: "StudentId",
                table: "Applications",
                type: "uniqueidentifier",
                nullable: false);

            migrationBuilder.CreateIndex(
                name: "IX_Applications_JobId_StudentId",
                table: "Applications",
                columns: new[] { "JobId", "StudentId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Applications_JobId_StudentId",
                table: "Applications");

            migrationBuilder.DropColumn(
                name: "StudentId",
                table: "PrivateJobInvitations");

            migrationBuilder.DropColumn(
                name: "StudentId",
                table: "Applications");

            migrationBuilder.AddColumn<int>(
                name: "StudentId",
                table: "PrivateJobInvitations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "StudentId",
                table: "Applications",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Applications_JobId_StudentId",
                table: "Applications",
                columns: new[] { "JobId", "StudentId" },
                unique: true);
        }
    }
}
