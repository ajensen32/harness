using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harness.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NamedApplications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_projects_repository",
                table: "Projects");

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "Projects",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "ux_projects_repository_name",
                table: "Projects",
                columns: new[] { "Repository", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_projects_repository_name",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "Projects");

            migrationBuilder.CreateIndex(
                name: "ux_projects_repository",
                table: "Projects",
                column: "Repository",
                unique: true);
        }
    }
}
