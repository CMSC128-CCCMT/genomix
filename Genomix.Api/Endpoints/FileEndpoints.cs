using Genomix.Api.Services;
using Genomix.Core.Entities;
using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.Features;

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
			try
			{
				var session = await fileSaveService.StartFileSaveAsync(
					request.UploaderID,
					request.FileName,
					request.FileSize,
					cancellationToken
				);

				return (IResult)Results.Created($"/api/files/uploads/{session.UploadID}", session);
			}
			catch (ArgumentException exception)
			{
				return Results.BadRequest(new { message = exception.Message });
			}
			catch (KeyNotFoundException exception)
			{
				return Results.NotFound(new { message = exception.Message });
			}
		}).WithName("StartFileUpload");


		/*
		--->> PUT endpoint at /api/files/uploads/<upload_id>/chunks/<index> {o}
		*/
		files.MapPut("/uploads/{id:guid}/chunks/{index:int}", async (
			Guid id,
			int index,
			Guid uploaderId,
			HttpContext httpContext,
			HttpRequest request,
			IFileSaveService fileSaveService,
			CancellationToken cancellationToken) =>
		{
			var requestSizeLimit = httpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
			if (requestSizeLimit is { IsReadOnly: false })
			{
				requestSizeLimit.MaxRequestBodySize = FileSaveService.ChunkSizeBytes;
			}

			if (request.ContentLength is not long contentLength)
			{
				return Results.BadRequest(new { message = "Content-Length is required for a chunk." });
			}

			try
			{
				await fileSaveService.SaveChunkAsync(
					id,
					uploaderId,
					index,
					request.Body,
					contentLength,
					cancellationToken);

				return (IResult)Results.NoContent();
			}
			catch (ArgumentException exception)
			{
				return Results.BadRequest(new { message = exception.Message });
			}
			catch (InvalidDataException exception)
			{
				return Results.BadRequest(new { message = exception.Message });
			}
			catch (KeyNotFoundException exception)
			{
				return Results.NotFound(new { message = exception.Message });
			}
			catch (UploadOwnershipException)
			{
				return Results.StatusCode(StatusCodes.Status403Forbidden);
			}
			catch (InvalidOperationException exception)
			{
				return Results.Conflict(new { message = exception.Message });
			}
		}).WithName("UploadFileChunk");


		/*
		--->> GET endpoint at /api/files/uploads/<upload_id>/missing-chunks {y}
		*/
		files.MapGet("/uploads/{id:guid}/missing-chunks", async (
			Guid id,
			Guid uploaderId,
			IFileSaveService fileSaveService,
			CancellationToken cancellationToken) =>
		{
			try
			{
				var missingChunks = await fileSaveService.GetMissingChunksAsync(
					id,
					uploaderId,
					cancellationToken);

				return (IResult)Results.Ok(new { UploadID = id, MissingChunks = missingChunks });
			}
			catch (KeyNotFoundException exception)
			{
				return Results.NotFound(new { message = exception.Message });
			}
			catch (UploadOwnershipException)
			{
				return Results.StatusCode(StatusCodes.Status403Forbidden);
			}
			catch (InvalidOperationException exception)
			{
				return Results.Conflict(new { message = exception.Message });
			}
		}).WithName("GetMissingUploadChunks");


		/*
		--->> POST endpoint at /api/files/uploads/<upload_id>/complete {g}
		*/
		files.MapPost("/uploads/{id:guid}/complete", async (
			Guid id,
			Guid uploaderId,
			IFileSaveService fileSaveService,
			CancellationToken cancellationToken) =>
		{
			try
			{
				var file = await fileSaveService.CompleteUploadAsync(
					id,
					uploaderId,
					cancellationToken);

				var response = new FileSummary(
					file.FileID,
					file.ProducerID,
					file.OriginalFileName,
					file.Format,
					file.Size,
					file.Checksum,
					file.CreatedAt);

				return (IResult)Results.Created($"/api/files/{file.FileID}", response);
			}
			catch (KeyNotFoundException exception)
			{
				return Results.NotFound(new { message = exception.Message });
			}
			catch (UploadOwnershipException)
			{
				return Results.StatusCode(StatusCodes.Status403Forbidden);
			}
			catch (InvalidOperationException exception)
			{
				return Results.Conflict(new { message = exception.Message });
			}
		}).WithName("CompleteFileUpload");


		/*
		--->> GET endpoint at /api/files/uploads {b}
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


		/*
		--->> GET endpoint at /api/files/upload/<id> {i}
		*/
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
		--->> GET endpoint at /api/files {v}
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
		--->> GET endpoint at /api/files/<file_id> {r}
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

		files.MapGet("/{id:guid}/download", async (
			Guid id, GenomixDbContext db, CancellationToken cancellationToken) =>
		{
			var path = await db.Files.AsNoTracking()
				.Where(file => file.FileID == id)
				.Select(file => new { file.ServerPath, file.OriginalFileName })
				.SingleOrDefaultAsync(cancellationToken);
			return path is null || !System.IO.File.Exists(path.ServerPath)
				? Results.NotFound()
				: Results.File(path.ServerPath, "application/octet-stream", path.OriginalFileName);
		}).WithName("DownloadFile");


		return app;
	}
}


// DTOs {i}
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

public sealed record StartUploadRequest(
	Guid UploaderID,
	string FileName,
	long FileSize
);
