using Genomix.Core.Entities;
using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Api.Endpoints;

internal static class JobEndpoints
{
	internal static IEndpointRouteBuilder MapJobEndpoints(this IEndpointRouteBuilder app)
	{
		var jobs = app.MapGroup("/api/jobs").WithTags("Jobs");

		/*
		--->> POST endpoint at /api/jobs {g}
		*/
		jobs.MapPost("", async (
			CreateJobRequest request,
			GenomixDbContext db,
			CancellationToken cancellationToken
		) =>
		{
			if (!await db.UserAccounts.AnyAsync(
				user => user.UserID == request.RequesterID,
				cancellationToken
			))
			{
				return Results.NotFound(new { message = "Requester not found." });
			}

			if (!await db.Tools.AnyAsync(
				tool => tool.ToolID == request.ToolID,
				cancellationToken
			))
			{
				return Results.NotFound(new { message = "Tool not found." });
			}

			var job = new Job(
				Guid.NewGuid(),
				request.RequesterID,
				request.ToolID,
				request.Parameters ?? new Dictionary<string, object>(),
				request.Arguments,
				DateTime.UtcNow,
				null,
				null,
				JobStatus.QUEUED,
				string.Empty,
				0,
				null
			);

			db.Jobs.Add(job);
			await db.SaveChangesAsync(cancellationToken);

			return Results.Accepted(
				$"/api/jobs/{job.JobID}",
				new { job.JobID, job.Status, job.CreatedAt }
			);
		});


		/*
		--->> GET endpoint at /api/jobs {y}
		*/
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

		
		/*
		--->> GET endpoint at /api/jobs/<job_id> {v}
		*/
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


		return app;
	}
}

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

public sealed record CreateJobRequest(
	Guid RequesterID,
	Guid ToolID,
	string Arguments,
	Dictionary<string, object>? Parameters
);
