using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Genomix.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddJobOutputTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "JobOutput",
                columns: table => new
                {
                    JobOutputID = table.Column<Guid>(type: "TEXT", nullable: false),
                    JobID = table.Column<Guid>(type: "TEXT", nullable: false),
                    FileID = table.Column<Guid>(type: "TEXT", nullable: false),
                    OutputName = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobOutput", x => x.JobOutputID);
                    table.ForeignKey(
                        name: "FK_JobOutput_Files_FileID",
                        column: x => x.FileID,
                        principalTable: "Files",
                        principalColumn: "FileID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JobOutput_Jobs_JobID",
                        column: x => x.JobID,
                        principalTable: "Jobs",
                        principalColumn: "JobID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_JobOutput_FileID",
                table: "JobOutput",
                column: "FileID");

            migrationBuilder.CreateIndex(
                name: "IX_JobOutput_JobID",
                table: "JobOutput",
                column: "JobID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "JobOutput");
        }
    }
}
