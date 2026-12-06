using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harness.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BackgroundQueue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "BackgroundPending",
                table: "BoardRow",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BackgroundPending",
                table: "BoardRow");
        }
    }
}
