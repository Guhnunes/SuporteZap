using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SuporteZap.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLastSelectedInstanceToUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LastSelectedInstance",
                table: "Users",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastSelectedInstance",
                table: "Users");
        }
    }
}
