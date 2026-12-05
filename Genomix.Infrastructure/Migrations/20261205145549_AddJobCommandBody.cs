using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Genomix.Infrastructure.Migrations;

[DbContext(typeof(GenomixDbContext))]
[Migration("20261205145549_AddJobCommandBody")]
public partial class AddJobCommandBody : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "CommandBody",
            table: "Jobs",
            type: "TEXT",
            nullable: false,
            defaultValueSql: "'[]'");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "CommandBody",
            table: "Jobs");
    }
}
