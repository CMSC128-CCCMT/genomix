using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Api.Endpoints;

internal static class FileEndpoints
{
	internal static IEndpointRouteBuilder MapFileEndpoints(this IEndpointRouteBuilder app)
	{
		var files = app.MapGroup("/api/files").WithTags("Files");
		
		/*
		--->> GET endpoint at /api/files {y}
		*/
		files.MapGet("", async (GenomixDbContext db, CancellationToken cancellationToken) =>
		{
			var results = await db.Files
				.AsNoTracking()
				.OrderByDescending(file => file.CreatedAt)
				.Select(file => new FileSummary(
					file.FileID,
					file.ProducerID,
					file.OriginalFileName,
					file.Format,
					file.Size,
					file.Checksum,
					file.CreatedAt))
				.ToListAsync(cancellationToken);

			return Results.Ok(results);
		}).WithName("GetFiles");


		/*
		--->> GET endpoint at /api/files/<file_id> {v}
		*/
		files.MapGet("/{id:guid}", async (Guid id, GenomixDbContext db, CancellationToken cancellationToken) =>
		{
			var result = await db.Files
				.AsNoTracking()
				.Where(file => file.FileID == id)
				.Select(file => new FileSummary(
					file.FileID,
					file.ProducerID,
					file.OriginalFileName,
					file.Format,
					file.Size,
					file.Checksum,
					file.CreatedAt))
				.SingleOrDefaultAsync(cancellationToken);

			return result is null ? (IResult)Results.NotFound() : Results.Ok(result);
		}).WithName("GetFileById");


		return app;
	}
}

public sealed record FileSummary(
	Guid FileID,
	Guid? ProducerID,
	string OriginalFileName,
	string Format,
	int Size,
	int Checksum,
	DateTime CreatedAt
);
