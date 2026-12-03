using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NormControlDatabaseImplement.Migrations
{
    /// <inheritdoc />
    public partial class StudentEmailGroupUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Students_Email",
                table: "Students");

            migrationBuilder.CreateIndex(
                name: "IX_Students_Email_GroupName",
                table: "Students",
                columns: new[] { "Email", "GroupName" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Students_Email_GroupName",
                table: "Students");

            migrationBuilder.CreateIndex(
                name: "IX_Students_Email",
                table: "Students",
                column: "Email",
                unique: true);
        }
    }
}
