using Genomix.Core.Entities;
using Genomix.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Tests;

public class ToolPortPersistenceTests
{
	[Fact]
	public async Task ToolPorts_RoundTripAndTrackListChanges()
	{
		await using var connection = new SqliteConnection("Data Source=:memory:");
		await connection.OpenAsync();
		var options = new DbContextOptionsBuilder<GenomixDbContext>()
			.UseSqlite(connection)
			.Options;
		await using var db = new GenomixDbContext(options);
		await db.Database.EnsureCreatedAsync();

		var toolId = Guid.NewGuid();
		db.Tools.Add(new Tool(
			toolId,
			"Test tool",
			"",
			"",
			"test:latest",
			InstallStatus.INSTALLED,
			DateTime.UtcNow,
			[new ToolPort("reads", "Reads", ["fastq", "fastq.gz"])],
			[new ToolPort("report", "Report", ["html"])],
			"run [[reads]]"));
		await db.SaveChangesAsync();
		db.ChangeTracker.Clear();

		var loaded = await db.Tools.SingleAsync(tool => tool.ToolID == toolId);
		Assert.Equal("reads", loaded.InputPorts.Single().Id);
		Assert.Equal(new[] { "fastq", "fastq.gz" }, loaded.InputPorts.Single().Formats);
		var summaryPorts = await db.Tools
			.AsNoTracking()
			.Select(tool => new { tool.InputPorts, tool.OutputPorts })
			.SingleAsync();
		Assert.Equal("report", summaryPorts.OutputPorts.Single().Id);

		loaded.OutputPorts.Add(new ToolPort("archive", "Archive", ["zip"]));
		await db.SaveChangesAsync();
		db.ChangeTracker.Clear();

		loaded = await db.Tools.SingleAsync(tool => tool.ToolID == toolId);
		Assert.Equal(new[] { "report", "archive" }, loaded.OutputPorts.Select(port => port.Id));
	}
}
