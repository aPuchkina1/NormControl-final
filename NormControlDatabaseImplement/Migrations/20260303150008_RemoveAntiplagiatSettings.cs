using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NormControlDatabaseImplement.Migrations
{
    /// <inheritdoc />
    public partial class RemoveAntiplagiatSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AntiplagiatSettings");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AntiplagiatSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    Login = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PasswordEnc = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    WsdlUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AntiplagiatSettings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AntiplagiatSettings_WsdlUrl",
                table: "AntiplagiatSettings",
                column: "WsdlUrl",
                unique: true);
        }
    }
}
