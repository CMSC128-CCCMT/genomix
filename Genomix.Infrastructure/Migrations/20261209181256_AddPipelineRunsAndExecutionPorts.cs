using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Genomix.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPipelineRunsAndExecutionPorts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_JobOutputs_JobID",
                table: "JobOutputs");

            migrationBuilder.AddColumn<string>(
                name: "DestinationInputName",
                table: "WorkflowEdges",
                type: "TEXT",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SourceOutputName",
                table: "WorkflowEdges",
                type: "TEXT",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "PipelineRunID",
                table: "Jobs",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkflowNodeID",
                table: "Jobs",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PipelineRuns",
                columns: table => new
                {
                    PipelineRunID = table.Column<Guid>(type: "TEXT", nullable: false),
                    WorkflowID = table.Column<Guid>(type: "TEXT", nullable: false),
                    RequesterID = table.Column<Guid>(type: "TEXT", nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    FinishedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ErrorMessage = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PipelineRuns", x => x.PipelineRunID);
                    table.ForeignKey(
                        name: "FK_PipelineRuns_UserAccounts_RequesterID",
                        column: x => x.RequesterID,
                        principalTable: "UserAccounts",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PipelineRuns_Workflows_WorkflowID",
                        column: x => x.WorkflowID,
                        principalTable: "Workflows",
                        principalColumn: "WorkflowID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_PipelineRunID_WorkflowNodeID",
                table: "Jobs",
                columns: new[] { "PipelineRunID", "WorkflowNodeID" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_WorkflowNodeID",
                table: "Jobs",
                column: "WorkflowNodeID");

            migrationBuilder.CreateIndex(
                name: "IX_JobOutputs_JobID_OutputName",
                table: "JobOutputs",
                columns: new[] { "JobID", "OutputName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PipelineRuns_RequesterID",
                table: "PipelineRuns",
                column: "RequesterID");

            migrationBuilder.CreateIndex(
                name: "IX_PipelineRuns_Status_CreatedAt",
                table: "PipelineRuns",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PipelineRuns_WorkflowID",
                table: "PipelineRuns",
                column: "WorkflowID");

            migrationBuilder.AddForeignKey(
                name: "FK_Jobs_PipelineRuns_PipelineRunID",
                table: "Jobs",
                column: "PipelineRunID",
                principalTable: "PipelineRuns",
                principalColumn: "PipelineRunID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Jobs_WorkflowNodes_WorkflowNodeID",
                table: "Jobs",
                column: "WorkflowNodeID",
                principalTable: "WorkflowNodes",
                principalColumn: "WorkflowNodeID",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Jobs_PipelineRuns_PipelineRunID",
                table: "Jobs");

            migrationBuilder.DropForeignKey(
                name: "FK_Jobs_WorkflowNodes_WorkflowNodeID",
                table: "Jobs");

            migrationBuilder.DropTable(
                name: "PipelineRuns");

            migrationBuilder.DropIndex(
                name: "IX_Jobs_PipelineRunID_WorkflowNodeID",
                table: "Jobs");

            migrationBuilder.DropIndex(
                name: "IX_Jobs_WorkflowNodeID",
                table: "Jobs");

            migrationBuilder.DropIndex(
                name: "IX_JobOutputs_JobID_OutputName",
                table: "JobOutputs");

            migrationBuilder.DropColumn(
                name: "DestinationInputName",
                table: "WorkflowEdges");

            migrationBuilder.DropColumn(
                name: "SourceOutputName",
                table: "WorkflowEdges");

            migrationBuilder.DropColumn(
                name: "PipelineRunID",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "WorkflowNodeID",
                table: "Jobs");

            migrationBuilder.CreateIndex(
                name: "IX_JobOutputs_JobID",
                table: "JobOutputs",
                column: "JobID");
        }
    }
}
