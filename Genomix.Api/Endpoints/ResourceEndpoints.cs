using Genomix.Core.Entities;
using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Api.Endpoints;

// Class: ResourceEndpoints.cs {white}
/*
This class contains the definition of the endpoints that let the 
frontend access data from the database.

Currently contains GET endpoints to retrieve all users, tools, jobs, 
and files, as well as GET endpoints to retrieve a single user, tool, 
job, or file by its ID.
*/


public static class ResourceEndpoints
{
	public static IEndpointRouteBuilder MapResourceEndpoints(this IEndpointRouteBuilder app)
	{
		var users = app.MapGroup("/api/users").WithTags("Users");
		users.MapGet("", async (GenomixDbContext db, CancellationToken cancellationToken) =>
		{
			var results = await db.UserAccount
				.AsNoTracking()
				.OrderBy(user => user.Username)
				.Select(user => new UserSummary(user.UserID, user.Username))
				.ToListAsync(cancellationToken);

			return Results.Ok(results);
		}).WithName("GetUsers");

		users.MapGet("/{id:guid}", async (Guid id, GenomixDbContext db, CancellationToken cancellationToken) =>
		{
			var result = await db.UserAccount
				.AsNoTracking()
				.Where(user => user.UserID == id)
				.Select(user => new UserSummary(user.UserID, user.Username))
				.SingleOrDefaultAsync(cancellationToken);

			return result is null ? (IResult)Results.NotFound() : Results.Ok(result);
		}).WithName("GetUserById");

		var tools = app.MapGroup("/api/tools").WithTags("Tools");
		tools.MapGet("", async (GenomixDbContext db, CancellationToken cancellationToken) =>
		{
			var results = await db.Tool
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

		tools.MapGet("/{id:guid}", async (Guid id, GenomixDbContext db, CancellationToken cancellationToken) =>
		{
			var result = await db.Tool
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

		var jobs = app.MapGroup("/api/jobs").WithTags("Jobs");
		jobs.MapGet("", async (GenomixDbContext db, CancellationToken cancellationToken) =>
		{
			var results = await db.Jobs
				.AsNoTracking()
				.OrderByDescending(job => job.CreatedAt)
				.Select(job => new JobSummary(
					job.JobID,
					job.RequesterID,
					job.ToolID,
					job.Parameters,
					job.CreatedAt,
					job.StartedAt,
					job.FinishedAt,
					job.Status,
					job.ContainerID,
					job.ExitCode,
					job.ErrorMessage))
				.ToListAsync(cancellationToken);

			return Results.Ok(results);
		}).WithName("GetJobs");

		jobs.MapGet("/{id:guid}", async (Guid id, GenomixDbContext db, CancellationToken cancellationToken) =>
		{
			var result = await db.Jobs
				.AsNoTracking()
				.Where(job => job.JobID == id)
				.Select(job => new JobSummary(
					job.JobID,
					job.RequesterID,
					job.ToolID,
					job.Parameters,
					job.CreatedAt,
					job.StartedAt,
					job.FinishedAt,
					job.Status,
					job.ContainerID,
					job.ExitCode,
					job.ErrorMessage))
				.SingleOrDefaultAsync(cancellationToken);

			return result is null ? (IResult)Results.NotFound() : Results.Ok(result);
		}).WithName("GetJobById");

		var files = app.MapGroup("/api/files").WithTags("Files");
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

public sealed record UserSummary(Guid UserID, string Username);

public sealed record ToolSummary(
	Guid ToolID,
	string Name,
	string Description,
	string ImageDigest,
	string ImageReference,
	InstallStatus Status,
	DateTime InstalledAt);

public sealed record JobSummary(
	Guid JobID,
	Guid RequesterID,
	Guid ToolID,
	Dictionary<string, object> Parameters,
	DateTime CreatedAt,
	DateTime? StartedAt,
	DateTime? FinishedAt,
	JobStatus Status,
	string ContainerID,
	int ExitCode,
	string? ErrorMessage);

public sealed record FileSummary(
	Guid FileID,
	Guid ProducerID,
	string OriginalFileName,
	string Format,
	int Size,
	int Checksum,
	DateTime CreatedAt);
