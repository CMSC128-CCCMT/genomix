using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Genomix.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateJobTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Jobs_Status",
                table: "Jobs");

            migrationBuilder.RenameColumn(
                name: "Status",
                table: "Jobs",
                newName: "status");

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_RequesterID",
                table: "Jobs",
                column: "RequesterID");

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_ToolID",
                table: "Jobs",
                column: "ToolID");

            migrationBuilder.AddForeignKey(
                name: "FK_Jobs_Tool_ToolID",
                table: "Jobs",
                column: "ToolID",
                principalTable: "Tool",
                principalColumn: "ToolID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Jobs_UserAccount_RequesterID",
                table: "Jobs",
                column: "RequesterID",
                principalTable: "UserAccount",
                principalColumn: "UserID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Jobs_Tool_ToolID",
                table: "Jobs");

            migrationBuilder.DropForeignKey(
                name: "FK_Jobs_UserAccount_RequesterID",
                table: "Jobs");

            migrationBuilder.DropIndex(
                name: "IX_Jobs_RequesterID",
                table: "Jobs");

            migrationBuilder.DropIndex(
                name: "IX_Jobs_ToolID",
                table: "Jobs");

            migrationBuilder.RenameColumn(
                name: "status",
                table: "Jobs",
                newName: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_Status",
                table: "Jobs",
                column: "Status");
        }
    }
}
