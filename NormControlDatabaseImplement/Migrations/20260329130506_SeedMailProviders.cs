using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NormControlDatabaseImplement.Migrations
{
    /// <inheritdoc />
    public partial class SeedMailProviders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "MailProviders",
                keyColumn: "Id",
                keyValue: 3,
                column: "Name",
                value: "Mail.ru");

            migrationBuilder.UpdateData(
                table: "MailProviders",
                keyColumn: "Id",
                keyValue: 4,
                column: "Name",
                value: "ULSTU");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "MailProviders",
                keyColumn: "Id",
                keyValue: 3,
                column: "Name",
                value: "MailRu");

            migrationBuilder.UpdateData(
                table: "MailProviders",
                keyColumn: "Id",
                keyValue: 4,
                column: "Name",
                value: "Ulstu");
        }
    }
}
