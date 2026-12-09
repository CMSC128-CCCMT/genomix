using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Genomix.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ToolPortsAndRemoveWorkflowCommandOverride : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CommandOverride",
                table: "WorkflowNodes");

            migrationBuilder.RenameColumn(
                name: "OutputFormats",
                table: "Tools",
                newName: "OutputPorts");

            migrationBuilder.RenameColumn(
                name: "InputFormats",
                table: "Tools",
                newName: "InputPorts");

            migrationBuilder.Sql(
                """
                UPDATE Tools
                SET InputPorts = CASE
                    WHEN json_valid(InputPorts) THEN
                        CASE WHEN json_type(InputPorts) = 'array' AND json_array_length(InputPorts) > 0 THEN
                            json_array(json_object(
                                'Id', 'file',
                                'Label', 'Input',
                                'Formats', json(COALESCE((
                                    SELECT json_group_array(lower(trim(ltrim(value, '.'))))
                                    FROM json_each(InputPorts)
                                    WHERE type = 'text' AND length(trim(ltrim(value, '.'))) > 0
                                ), '[]'))
                            ))
                        ELSE '[]' END
                    ELSE '[]' END;

                UPDATE Tools
                SET OutputPorts = CASE
                    WHEN json_valid(OutputPorts) THEN
                        CASE WHEN json_type(OutputPorts) = 'array' AND json_array_length(OutputPorts) > 0 THEN
                            json_array(json_object(
                                'Id', 'output',
                                'Label', 'Output',
                                'Formats', json(COALESCE((
                                    SELECT json_group_array(lower(trim(ltrim(value, '.'))))
                                    FROM json_each(OutputPorts)
                                    WHERE type = 'text' AND length(trim(ltrim(value, '.'))) > 0
                                ), '[]'))
                            ))
                        ELSE '[]' END
                    ELSE '[]' END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE Tools
                SET InputPorts = COALESCE((
                    SELECT json_group_array('.' || formats.value)
                    FROM json_each(InputPorts) AS ports,
                         json_each(ports.value, '$.Formats') AS formats
                ), '[]');

                UPDATE Tools
                SET OutputPorts = COALESCE((
                    SELECT json_group_array('.' || formats.value)
                    FROM json_each(OutputPorts) AS ports,
                         json_each(ports.value, '$.Formats') AS formats
                ), '[]');
                """);

            migrationBuilder.RenameColumn(
                name: "OutputPorts",
                table: "Tools",
                newName: "OutputFormats");

            migrationBuilder.RenameColumn(
                name: "InputPorts",
                table: "Tools",
                newName: "InputFormats");

            migrationBuilder.AddColumn<string>(
                name: "CommandOverride",
                table: "WorkflowNodes",
                type: "TEXT",
                nullable: true);
        }
    }
}
