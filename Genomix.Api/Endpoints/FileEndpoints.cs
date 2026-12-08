using Genomix.Api.Services;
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
			StartUploadRequest request,
			IFileSaveService fileSaveService,
			CancellationToken cancellationToken) =>
		{
			var session = await fileSaveService.StartFileSaveAsync(
				request.UploaderID,
				request.FileName,
				request.FileSize,
				cancellationToken
			);

			return Results.Created($"/api/files/uploads/{session.UploadID}", session);
		}).WithName("StartFileUpload");


		/*
		--->> GET endpoint at /api/files/upload {o}
		*/
		files.MapGet("/uploads", async (
			GenomixDbContext db,
			CancellationToken cancellationToken
		) =>
		{
			var results = await db.UploadSessions
				.AsNoTracking()
				.OrderByDescending(session => session.CreatedAt)
				.Select(session => new UploadSessionSummary(
					session.UploadID,
					session.UploaderID,
					session.OriginalFileName,
					session.FileSize,
					session.CreatedAt,
					session.ExpiredAt,
					session.Status))
				.ToListAsync(cancellationToken);
			
			return Results.Ok(results);
		}).WithName("GetUploadSessions");


		files.MapGet("/uploads/{id:guid}", async (
			Guid id,
			GenomixDbContext db,
			CancellationToken cancellationToken
		) =>
		{
			var result = await db.UploadSessions
				.AsNoTracking()
				.Where(session => session.UploadID == id)
				.Select(session => new UploadSessionSummary(
					session.UploadID,
					session.UploaderID,
					session.OriginalFileName,
					session.FileSize,
					session.CreatedAt,
					session.ExpiredAt,
					session.Status
				))
				.SingleOrDefaultAsync(cancellationToken);

			return result is null ? (IResult)Results.NotFound() : Results.Ok(result);
		}).WithName("GetUploadById");

		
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
		files.MapGet("/{id:guid}", async (
			Guid id, 
			GenomixDbContext db, 
			CancellationToken cancellationToken
		) =>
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


// DTOs {r}
/*
Are not one-to-one with the database entities. They are 
used to shape the data returned by the (GET) API endpoints, 
providing a simplified view of the underlying data structures.

Also help to decouple the API layer from the database layer, 
allowing for changes in the database schema without affecting 
the API contract + hides security-sensitive information.
*/
public sealed record FileSummary(
	Guid FileID,
	Guid? ProducerID,
	string OriginalFileName,
	string Format,
	long Size,
	int Checksum,
	DateTime CreatedAt
);

public sealed record UploadSessionSummary(
	Guid UploadID,
	Guid UploaderID,
	string OriginalFileName,
	long FileSize,
	DateTime CreatedAt,
	DateTime? ExpiredAt, 
	Status Status
);


public sealed record FileUploadRequest(
	Guid UploaderID,
	IFormFile FileContent,
	Dictionary<string, object> Parameters
);


public sealed record StartUploadRequest(
	Guid UploaderID,
	string FileName,
	long FileSize
);