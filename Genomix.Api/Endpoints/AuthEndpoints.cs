using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Api.Endpoints;

public record LoginRequest(string? Name);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        // Name-only login: picks an existing user. This is not security.
        app.MapPost("/auth/login", async (LoginRequest req, GenomixDbContext db) =>
        {
            var name = req.Name?.Trim();
            if (string.IsNullOrEmpty(name))
                return Results.BadRequest(new { message = "Name is required" });

            // Case-insensitive match
            var user = await db.UserAccounts
                .FirstOrDefaultAsync(u => u.Username.ToLower() == name.ToLower());

            return user is null
                ? Results.NotFound(new { message = "User not found" })
                : Results.Ok(new { user.UserID, user.Username });
        });
    }
}
