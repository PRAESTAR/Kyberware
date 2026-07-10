using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kyberware.Infrastructure.Persistence.Sql.Migrations
{
    /// <inheritdoc />
    public partial class AddUserDisplayNameIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SystemInfo",
                keyColumn: "Id",
                keyValue: 1,
                column: "SchemaVersion",
                value: "3");

            migrationBuilder.CreateIndex(
                name: "IX_Users_DisplayName",
                table: "Users",
                column: "DisplayName");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_DisplayName",
                table: "Users");

            migrationBuilder.UpdateData(
                table: "SystemInfo",
                keyColumn: "Id",
                keyValue: 1,
                column: "SchemaVersion",
                value: "2");
        }
    }
}
