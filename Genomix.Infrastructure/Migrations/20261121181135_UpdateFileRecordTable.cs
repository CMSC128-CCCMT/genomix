using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Genomix.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateFileRecordTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Files_ProducerID",
                table: "Files",
                column: "ProducerID");

            migrationBuilder.AddForeignKey(
                name: "FK_Files_Jobs_ProducerID",
                table: "Files",
                column: "ProducerID",
                principalTable: "Jobs",
                principalColumn: "JobID",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Files_Jobs_ProducerID",
                table: "Files");

            migrationBuilder.DropIndex(
                name: "IX_Files_ProducerID",
                table: "Files");
        }
    }
}
