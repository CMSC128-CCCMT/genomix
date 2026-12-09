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
	Guid toolID = "22222222-2222-2222-2222-222222222222"
	string name = "Alpine test tool"
	string description = "Local test tool record"
	string imageDigest = ""
	string imageReference = "alpine:3.21"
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
		if (!await db.Tools.AnyAsync(tool => tool.ToolID == toolId, cancellationToken))
		{
			db.Tools.Add(new Tool(
				toolID : toolId,
				name : "Alpine test tool",
				description : "Local test tool record",
				imageDigest : imageDigest,
				imageReference : "biocontainers/fastqc:v0.11.9_cv8",
				status : InstallStatus.NOT_INSTALLED,
				installedAt : DateTime.UtcNow,
				inputFormats : [".fastq"],
				outputFormats : [".html", ".txt"],
				command : "fastqc [[file]]"
			));
		}

		await db.SaveChangesAsync(cancellationToken);
	}
}