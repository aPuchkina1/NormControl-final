using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NormControlDatabaseImplement.Migrations
{
    /// <inheritdoc />
    public partial class FixPasswordEncAndFileHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AntiplagiatDocumentId",
                table: "WorkVersions");

            migrationBuilder.DropColumn(
                name: "AntiplagiatError",
                table: "WorkVersions");

            migrationBuilder.DropColumn(
                name: "AntiplagiatIndexState",
                table: "WorkVersions");

            migrationBuilder.DropColumn(
                name: "AntiplagiatLastSyncAt",
                table: "WorkVersions");

            migrationBuilder.DropColumn(
                name: "AntiplagiatUploadedAt",
                table: "WorkVersions");

            migrationBuilder.AlterColumn<string>(
                name: "PasswordEnc",
                table: "Users",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AntiplagiatDocumentId",
                table: "WorkVersions",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AntiplagiatError",
                table: "WorkVersions",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AntiplagiatIndexState",
                table: "WorkVersions",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AntiplagiatLastSyncAt",
                table: "WorkVersions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AntiplagiatUploadedAt",
                table: "WorkVersions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "PasswordEnc",
                table: "Users",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);
        }
    }
}
