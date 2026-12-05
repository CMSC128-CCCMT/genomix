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
		
		/* 
		Add the POST endpoint that lets the frontend add Job objects
		to the database.

		The Jobs are saved as QUEUED; a separate background worker
		still needs to execute it

		the POST endpoint is saved under the 'jobs' group of
		API endpoint
		*/
		jobs.MapPost("", async (
			CreateJobRequest request, // reminder: the form of the JSON is defined by this record
			GenomixDbContext db,
			CancellationToken cancellationToken) =>
		{
			/* 
			first, we validate if the RequesterID exists, and
			return a 404 Not Found + message otherwise

			note: the cancellationToken is entirely an internal object
			supplied by ASP.NET to the handler, that allows the database
			to cancel operation if the HTTP request is cancelled
			(though this doesnt automatically mean all work can be safely
			rolled-back)
			*/
			if (!await db.UserAccount.AnyAsync(
				user => user.UserID == request.RequesterID,
				cancellationToken
			))
			{
				return Results.NotFound(new { message = "Requester not found."});
			}

			/*
			second, we validate if the ToolID exists, and likewise
			return a 404 Not Found + message
			*/
			if (!await db.Tool.AnyAsync(
				tool => tool.ToolID == request.ToolID,
				cancellationToken
			))
			{
				return Results.NotFound(new { message = "Tool not found." });
			}

			/*
			If the data is valid, create a new Job object and then
			add it to the db (below)
			*/
			var job = new Job(
				Guid.NewGuid(),
				request.RequesterID,
				request.ToolID,
				request.Parameters ?? new Dictionary<string, object>(),
				request.Arguments ?? [],
				DateTime.UtcNow,
				null,
				null,
				JobStatus.QUEUED,
				string.Empty,
				0,
				null
			);

			db.Jobs.Add(job);

			/*
			Let the database process and save changes asynchronously,
			while also giving it the same cancellationToken for the same
			purpose earlier.

			Upon success, return a response to the client.
			*/
			await db.SaveChangesAsync(cancellationToken);
			return Results.Accepted(
				$"/api/jobs/{job.JobID}",
				new { job.JobID, job.Status, job.CreatedAt }
			);
		});
		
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
	DateTime CreatedAt
);


/*
CreateJobRequest is basically just a request DTO (the JSON
format the client needs to send to create a Job in the backend)
*/
public sealed record CreateJobRequest(
	Guid RequesterID,	// ID of the user who requested
	Guid ToolID, 		// an ID to an existing tool
	string[] Arguments, // the actual command they wanna run
	Dictionary<string, object>? Parameters
);