using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Genomix.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkflowEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Command",
                table: "Tools",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "InputFormats",
                table: "Tools",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OutputFormats",
                table: "Tools",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "Workflows",
                columns: table => new
                {
                    WorkflowID = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Workflows", x => x.WorkflowID);
                });

            migrationBuilder.CreateTable(
                name: "WorkflowNodes",
                columns: table => new
                {
                    WorkflowNodeID = table.Column<Guid>(type: "TEXT", nullable: false),
                    WorkflowID = table.Column<Guid>(type: "TEXT", nullable: false),
                    ToolID = table.Column<Guid>(type: "TEXT", nullable: false),
                    PosX = table.Column<int>(type: "INTEGER", nullable: false),
                    PosY = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowNodes", x => x.WorkflowNodeID);
                    table.ForeignKey(
                        name: "FK_WorkflowNodes_Tools_ToolID",
                        column: x => x.ToolID,
                        principalTable: "Tools",
                        principalColumn: "ToolID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkflowNodes_Workflows_WorkflowID",
                        column: x => x.WorkflowID,
                        principalTable: "Workflows",
                        principalColumn: "WorkflowID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkflowEdges",
                columns: table => new
                {
                    WorkflowEdgeID = table.Column<Guid>(type: "TEXT", nullable: false),
                    WorkflowID = table.Column<Guid>(type: "TEXT", nullable: false),
                    SourceNodeID = table.Column<Guid>(type: "TEXT", nullable: false),
                    DestinationNodeID = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowEdges", x => x.WorkflowEdgeID);
                    table.ForeignKey(
                        name: "FK_WorkflowEdges_WorkflowNodes_DestinationNodeID",
                        column: x => x.DestinationNodeID,
                        principalTable: "WorkflowNodes",
                        principalColumn: "WorkflowNodeID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkflowEdges_WorkflowNodes_SourceNodeID",
                        column: x => x.SourceNodeID,
                        principalTable: "WorkflowNodes",
                        principalColumn: "WorkflowNodeID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkflowEdges_Workflows_WorkflowID",
                        column: x => x.WorkflowID,
                        principalTable: "Workflows",
                        principalColumn: "WorkflowID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowEdges_DestinationNodeID",
                table: "WorkflowEdges",
                column: "DestinationNodeID");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowEdges_SourceNodeID",
                table: "WorkflowEdges",
                column: "SourceNodeID");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowEdges_WorkflowID_SourceNodeID_DestinationNodeID",
                table: "WorkflowEdges",
                columns: new[] { "WorkflowID", "SourceNodeID", "DestinationNodeID" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowNodes_ToolID",
                table: "WorkflowNodes",
                column: "ToolID");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowNodes_WorkflowID",
                table: "WorkflowNodes",
                column: "WorkflowID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkflowEdges");

            migrationBuilder.DropTable(
                name: "WorkflowNodes");

            migrationBuilder.DropTable(
                name: "Workflows");

            migrationBuilder.DropColumn(
                name: "Command",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "InputFormats",
                table: "Tools");

            migrationBuilder.DropColumn(
                name: "OutputFormats",
                table: "Tools");
        }
    }
}
