using Genomix.Core;

namespace Genomix.Api.Debug;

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
		await using var scope = app.Services.CreateAsyncScope();
		var db = scope.ServiceProvider.GetRequiredService<GenomixDbContext>();

		var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");
		if (!await db.UserAccount.AnyAsync(user => user.UserID == userId))
		{
			db.UserAccount.Add(new UserAccount(userId, "test-user"));
		}

		var toolId = Guid.Parse("22222222-2222-2222-2222-222222222222");
		if (!await db.Tool.AnyAsync(tool => tool.ToolID == toolId))
		{
			db.Tool.Add(new Tool(
				toolId,
				"Alpine test tool",
				"Local test tool record",
				"",
				"alpine:3.21",
				InstallStatus.NOT_INSTALLED,
				DateTime.UtcNow));
		}

		await db.SaveChangesAsync();
	}
}