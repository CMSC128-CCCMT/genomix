using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Api.Endpoints;

internal static class UserEndpoints
{
	internal static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
	{
		var users = app.MapGroup("/api/users").WithTags("Users");
		
		/*
		--->> GET endpoint at /api/users {y}
		*/
		users.MapGet("", async (GenomixDbContext db, CancellationToken cancellationToken) =>
		{
			var results = await db.UserAccounts
				.AsNoTracking()
				.OrderBy(user => user.Username)
				.Select(user => new UserSummary(user.UserID, user.Username))
				.ToListAsync(cancellationToken);

			return Results.Ok(results);
		}).WithName("GetUsers");


		/*
		--->> GET endpoint at /api/users/<user_id> {g}
		*/
		users.MapGet("/{id:guid}", async (Guid id, GenomixDbContext db, CancellationToken cancellationToken) =>
		{
			var result = await db.UserAccounts
				.AsNoTracking()
				.Where(user => user.UserID == id)
				.Select(user => new UserSummary(user.UserID, user.Username))
				.SingleOrDefaultAsync(cancellationToken);

			return result is null ? (IResult)Results.NotFound() : Results.Ok(result);
		}).WithName("GetUserById");


		return app;
	}
}

public sealed record UserSummary(Guid UserID, string Username);
