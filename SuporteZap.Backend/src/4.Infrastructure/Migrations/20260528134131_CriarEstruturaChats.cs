using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SuporteZap.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CriarEstruturaChats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Chats",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    InstanceName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false, defaultValue: "Contato Desconhecido"),
                    MsgContent = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    IsGroup = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chats", x => new { x.Id, x.InstanceName });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Chats");
        }
    }
}
