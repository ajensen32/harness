using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harness.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LocalCheckouts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "LocalOnly",
                table: "Projects",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "LocalPath",
                table: "Projects",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LocalOnly",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "LocalPath",
                table: "Projects");
        }
    }
}
