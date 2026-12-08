using Genomix.Core.Entities;
using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Api.Endpoints;

internal static class FileEndpoints
{
	internal static IEndpointRouteBuilder MapFileEndpoints(this IEndpointRouteBuilder app)
	{
		var files = app.MapGroup("/api/files").WithTags("Files");
		
		/*
		--->> POST endpoint at /api/files/uploads {r}
		*/
		// starts a new file upload
		files.MapPost("/uploads", async (
			FileUploadRequest request, 
			GenomixDbContext db, 
			CancellationToken cancellationToken
		) =>
		{
			if (!await db.UserAccount.AnyAsync(
				user => user.UserID == request.UploaderID,
				cancellationToken
			))
			{
				return Results.NotFound(new { message = "Uploader not found in database." });
			}

			var file = new FileRecord(
				fileID			: Guid.NewGuid(),
				producerID		: null,
				uploaderID		: request.UploaderID,
				originalFileName: request.FileContent.FileName,
				serverPath		: "C:/dev/Genomix/TestData",
				createdAt		: DateTime.Now,
				format			: ".balls", // FIX: replace later
				size			: 69, // FIX: replace later
				checksum		: 0
			);

			return Results.Accepted(
				// $"/api/jobs/{job.JobID}",
				// new { job.JobID, job.Status, job.CreatedAt }
			);
		});


		/*
		--->> POST endpoint at /api/files/upload {o}
		*/
		// files.MapPut("/upload/{id:}", async (
		// 	FileUploadRequest request, 
		// 	GenomixDbContext db, 
		// 	CancellationToken cancellationToken
		// ) =>
		// {}

		
		/*
		--->> GET endpoint at /api/files {y}
		*/
		files.MapGet("", async (
			GenomixDbContext db, 
			CancellationToken cancellationToken
		) =>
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
	long Size,
	int Checksum,
	DateTime CreatedAt
);


public sealed record FileUploadRequest(
	Guid UploaderID,
	IFormFile FileContent,
	Dictionary<string, object> Parameters
);