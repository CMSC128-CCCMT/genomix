using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Genomix.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkflowNodeTypesAndFileReference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "ToolID",
                table: "WorkflowNodes",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "TEXT");

            migrationBuilder.AddColumn<string>(
                name: "CommandOverride",
                table: "WorkflowNodes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FileID",
                table: "WorkflowNodes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "WorkflowNodes",
                type: "TEXT",
                nullable: false,
                defaultValue: "TOOL");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowNodes_FileID",
                table: "WorkflowNodes",
                column: "FileID");

            migrationBuilder.AddForeignKey(
                name: "FK_WorkflowNodes_Files_FileID",
                table: "WorkflowNodes",
                column: "FileID",
                principalTable: "Files",
                principalColumn: "FileID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WorkflowNodes_Files_FileID",
                table: "WorkflowNodes");

            migrationBuilder.DropIndex(
                name: "IX_WorkflowNodes_FileID",
                table: "WorkflowNodes");

            migrationBuilder.DropColumn(
                name: "CommandOverride",
                table: "WorkflowNodes");

            migrationBuilder.DropColumn(
                name: "FileID",
                table: "WorkflowNodes");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "WorkflowNodes");

            migrationBuilder.AlterColumn<Guid>(
                name: "ToolID",
                table: "WorkflowNodes",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "TEXT",
                oldNullable: true);
        }
    }
}
