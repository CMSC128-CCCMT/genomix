using System.Text.Json.Serialization;
using Genomix.Core.Entities;
using Genomix.Api.Endpoints;
using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Api.Seeding;

// Debug tool: UserToolSeeder.cs {white}
/*
Invoke the static method SeedAsync() to seed a dummy user
and dummy tool into the DB for early-development debugging.

The seeded information:

UserAccount {
	UserID = "11111111-1111-1111-1111-111111111111"
	Username = "test-user"
}

Tool {
	Guid toolID = "22222222-2222-2222-2222-222222222225"
	string name = "FastQC"
	string description = "Quality reports for FASTQ sequencing reads."
	string imageReference = "biocontainers/fastqc:v0.11.9_cv8"
	InstallStatus status = InstallStatus.NOT_INSTALLED
	DateTime installedAt = DateTime.UtcNow
}
*/


public static class UserToolSeeder
{
	public static async Task SeedAsync(
		IServiceProvider services,
		CancellationToken cancellationToken
	)
	{
		await using var scope = services.CreateAsyncScope();
		var db = scope.ServiceProvider.GetRequiredService<GenomixDbContext>();

		var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");
		if (!await db.UserAccounts.AnyAsync(user => user.UserID == userId))
		{
			db.UserAccounts.Add(new UserAccount(userId, "test-user"));
		}

		var imageDigest = "sha256:7b8f85bb68da3a0905aa05f525bf41a5ac888844fcafcd3449427d3e88991a23";
		var toolId = Guid.Parse("22222222-2222-2222-2222-222222222225");
		var inputPorts = new List<ToolPort>
		{
			new("file", "Sequence reads", ["fastq", "fastq.gz"])
		};
		var outputPorts = new List<ToolPort>
		{
			new("report", "HTML report", ["html"]),
			new("archive", "Raw data archive", ["zip"])
		};
		var seededTool = await db.Tools.SingleOrDefaultAsync(
			tool => tool.ToolID == toolId,
			cancellationToken);
		if (seededTool is null)
		{
			db.Tools.Add(new Tool(
				toolId,
				"FastQC",
				"Quality reports for FASTQ sequencing reads.",
				imageDigest,
				"biocontainers/fastqc:v0.11.9_cv8",
				InstallStatus.NOT_INSTALLED,
				DateTime.UtcNow,
				inputPorts,
				outputPorts,
				"fastqc [[file]] -o /tmp && cp /tmp/*_fastqc.html /out/report.html && cp /tmp/*_fastqc.zip /out/archive.zip"));
		}
		else
		{
			seededTool.Name = "FastQC";
			seededTool.Description = "Quality reports for FASTQ sequencing reads.";
			seededTool.ImageReference = "biocontainers/fastqc:v0.11.9_cv8";
			seededTool.InputPorts = inputPorts;
			seededTool.OutputPorts = outputPorts;
			seededTool.Command = "fastqc [[file]] -o /tmp && cp /tmp/*_fastqc.html /out/report.html && cp /tmp/*_fastqc.zip /out/archive.zip";
		}

		await db.SaveChangesAsync(cancellationToken);
	}
}