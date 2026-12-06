using Genomix.Core.Entities;
using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Api.Endpoints;

internal static class ToolEndpoints
{
	internal static IEndpointRouteBuilder MapToolEndpoints(this IEndpointRouteBuilder app)
	{
		var tools = app.MapGroup("/api/tools").WithTags("Tools");
		
		/*
		--->> GET endpoint at /api/tools/ {v}
		*/
		tools.MapGet("", async (GenomixDbContext db, CancellationToken cancellationToken) =>
		{
			var results = await db.Tools
				.AsNoTracking()
				.OrderBy(tool => tool.Name)
				.Select(tool => new ToolSummary(
					tool.ToolID,
					tool.Name,
					tool.Description,
					tool.ImageDigest,
					tool.ImageReference,
					tool.Status,
					tool.InstalledAt))
				.ToListAsync(cancellationToken);

			return Results.Ok(results);
		}).WithName("GetTools");


		/*
		--->> GET endpoint at /api/tools/<tool_id> {y}
		*/
		tools.MapGet("/{id:guid}", async (Guid id, GenomixDbContext db, CancellationToken cancellationToken) =>
		{
			var result = await db.Tools
				.AsNoTracking()
				.Where(tool => tool.ToolID == id)
				.Select(tool => new ToolSummary(
					tool.ToolID,
					tool.Name,
					tool.Description,
					tool.ImageDigest,
					tool.ImageReference,
					tool.Status,
					tool.InstalledAt))
				.SingleOrDefaultAsync(cancellationToken);

			return result is null ? (IResult)Results.NotFound() : Results.Ok(result);
		}).WithName("GetToolById");


		return app;
	}
}

public sealed record ToolSummary(
	Guid ToolID,
	string Name,
	string Description,
	string ImageDigest,
	string ImageReference,
	InstallStatus Status,
	DateTime InstalledAt);
