using Genomix.Core.Entities;
using Genomix.Infrastructure;
using Genomix.Api.Workers;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Api.Endpoints;

internal static class ToolEndpoints
{
	internal static IEndpointRouteBuilder MapToolEndpoints(this IEndpointRouteBuilder app)
	{
		var tools = app.MapGroup("/api/tools").WithTags("Tools");

		tools.MapPost("", async (
			CreateToolRequest request,
			GenomixDbContext db,
			ToolInstallQueue installQueue,
			CancellationToken cancellationToken) =>
		{
			var name = request.Name?.Trim();
			var imageReference = request.ImageReference?.Trim();
			if (string.IsNullOrWhiteSpace(name) || name.Length > 200 ||
				string.IsNullOrWhiteSpace(imageReference) || imageReference.Length > 500)
			{
				return Results.BadRequest(new { message = "Name (up to 200 characters) and image reference (up to 500 characters) are required." });
			}

			var tool = new Tool(
				Guid.NewGuid(),
				name,
				request.Description?.Trim() ?? string.Empty,
				string.Empty,
				imageReference,
				InstallStatus.INSTALLING,
				DateTime.UtcNow,
				[],
				[],
				string.Empty);

			db.Tools.Add(tool);
			await db.SaveChangesAsync(cancellationToken);
			installQueue.Enqueue(tool.ToolID);

			return Results.Accepted($"/api/tools/{tool.ToolID}", new
			{
				tool.ToolID,
				tool.Name,
				tool.ImageReference,
				tool.Status
			});
		}).WithName("InstallTool");
		
		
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

public sealed record CreateToolRequest(string Name, string ImageReference, string? Description);

public sealed record ToolSummary(
	Guid ToolID,
	string Name,
	string Description,
	string ImageDigest,
	string ImageReference,
	InstallStatus Status,
	DateTime InstalledAt);
