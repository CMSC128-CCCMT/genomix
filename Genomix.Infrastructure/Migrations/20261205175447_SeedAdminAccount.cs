using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Genomix.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedAdminAccount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_JobOutput_Files_FileID",
                table: "JobOutput");

            migrationBuilder.DropForeignKey(
                name: "FK_JobOutput_Jobs_JobID",
                table: "JobOutput");

            migrationBuilder.DropForeignKey(
                name: "FK_Jobs_Tool_ToolID",
                table: "Jobs");

            migrationBuilder.DropForeignKey(
                name: "FK_Jobs_UserAccount_RequesterID",
                table: "Jobs");

            migrationBuilder.DropPrimaryKey(
                name: "PK_UserAccount",
                table: "UserAccount");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Tool",
                table: "Tool");

            migrationBuilder.DropPrimaryKey(
                name: "PK_JobOutput",
                table: "JobOutput");

            migrationBuilder.RenameTable(
                name: "UserAccount",
                newName: "UserAccounts");

            migrationBuilder.RenameTable(
                name: "Tool",
                newName: "Tools");

            migrationBuilder.RenameTable(
                name: "JobOutput",
                newName: "JobOutputs");

            migrationBuilder.RenameIndex(
                name: "IX_UserAccount_Username",
                table: "UserAccounts",
                newName: "IX_UserAccounts_Username");

            migrationBuilder.RenameIndex(
                name: "IX_Tool_Status",
                table: "Tools",
                newName: "IX_Tools_Status");

            migrationBuilder.RenameIndex(
                name: "IX_JobOutput_JobID",
                table: "JobOutputs",
                newName: "IX_JobOutputs_JobID");

            migrationBuilder.RenameIndex(
                name: "IX_JobOutput_FileID",
                table: "JobOutputs",
                newName: "IX_JobOutputs_FileID");

            migrationBuilder.AddPrimaryKey(
                name: "PK_UserAccounts",
                table: "UserAccounts",
                column: "UserID");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Tools",
                table: "Tools",
                column: "ToolID");

            migrationBuilder.AddPrimaryKey(
                name: "PK_JobOutputs",
                table: "JobOutputs",
                column: "JobOutputID");

            migrationBuilder.InsertData(
                table: "UserAccounts",
                columns: new[] { "UserID", "Username" },
                values: new object[] { new Guid("3f2504e0-4f89-41d3-9a0c-0305e82c3301"), "admin" });

            migrationBuilder.AddForeignKey(
                name: "FK_JobOutputs_Files_FileID",
                table: "JobOutputs",
                column: "FileID",
                principalTable: "Files",
                principalColumn: "FileID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_JobOutputs_Jobs_JobID",
                table: "JobOutputs",
                column: "JobID",
                principalTable: "Jobs",
                principalColumn: "JobID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Jobs_Tools_ToolID",
                table: "Jobs",
                column: "ToolID",
                principalTable: "Tools",
                principalColumn: "ToolID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Jobs_UserAccounts_RequesterID",
                table: "Jobs",
                column: "RequesterID",
                principalTable: "UserAccounts",
                principalColumn: "UserID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_JobOutputs_Files_FileID",
                table: "JobOutputs");

            migrationBuilder.DropForeignKey(
                name: "FK_JobOutputs_Jobs_JobID",
                table: "JobOutputs");

            migrationBuilder.DropForeignKey(
                name: "FK_Jobs_Tools_ToolID",
                table: "Jobs");

            migrationBuilder.DropForeignKey(
                name: "FK_Jobs_UserAccounts_RequesterID",
                table: "Jobs");

            migrationBuilder.DropPrimaryKey(
                name: "PK_UserAccounts",
                table: "UserAccounts");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Tools",
                table: "Tools");

            migrationBuilder.DropPrimaryKey(
                name: "PK_JobOutputs",
                table: "JobOutputs");

            migrationBuilder.DeleteData(
                table: "UserAccounts",
                keyColumn: "UserID",
                keyValue: new Guid("3f2504e0-4f89-41d3-9a0c-0305e82c3301"));

            migrationBuilder.RenameTable(
                name: "UserAccounts",
                newName: "UserAccount");

            migrationBuilder.RenameTable(
                name: "Tools",
                newName: "Tool");

            migrationBuilder.RenameTable(
                name: "JobOutputs",
                newName: "JobOutput");

            migrationBuilder.RenameIndex(
                name: "IX_UserAccounts_Username",
                table: "UserAccount",
                newName: "IX_UserAccount_Username");

            migrationBuilder.RenameIndex(
                name: "IX_Tools_Status",
                table: "Tool",
                newName: "IX_Tool_Status");

            migrationBuilder.RenameIndex(
                name: "IX_JobOutputs_JobID",
                table: "JobOutput",
                newName: "IX_JobOutput_JobID");

            migrationBuilder.RenameIndex(
                name: "IX_JobOutputs_FileID",
                table: "JobOutput",
                newName: "IX_JobOutput_FileID");

            migrationBuilder.AddPrimaryKey(
                name: "PK_UserAccount",
                table: "UserAccount",
                column: "UserID");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Tool",
                table: "Tool",
                column: "ToolID");

            migrationBuilder.AddPrimaryKey(
                name: "PK_JobOutput",
                table: "JobOutput",
                column: "JobOutputID");

            migrationBuilder.AddForeignKey(
                name: "FK_JobOutput_Files_FileID",
                table: "JobOutput",
                column: "FileID",
                principalTable: "Files",
                principalColumn: "FileID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_JobOutput_Jobs_JobID",
                table: "JobOutput",
                column: "JobID",
                principalTable: "Jobs",
                principalColumn: "JobID",
                onDelete: ReferentialAction.Cascade);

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
    }
}
