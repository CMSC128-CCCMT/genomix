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
			if (!await db.UserAccount.AnyAsync(
				user => user.UserID == request.RequesterID,
				cancellationToken
			))
			{
				return Results.NotFound(new { message = "Requester not found." });
			}

			var tool = await db.Tool.SingleOrDefaultAsync(
				tool => tool.ToolID == request.ToolID,
				cancellationToken
			);
			if (tool is null)
			{
				return Results.NotFound(new { message = "Tool not found." });
			}

			FileRecord? inputFile = null;
			if (request.InputFileID is Guid inputFileId)
			{
				inputFile = await db.Files.SingleOrDefaultAsync(
					file => file.FileID == inputFileId,
					cancellationToken);
				if (inputFile is null)
				{
					return Results.NotFound(new { message = "Input file not found." });
				}

				if (!tool.ImageReference.Contains("fastqc", StringComparison.OrdinalIgnoreCase))
				{
					return Results.BadRequest(new { message = "Uploaded-file runs currently require a FastQC tool." });
				}
			}

			var job = new Job(
				Guid.NewGuid(),
				request.RequesterID,
				request.ToolID,
				request.Parameters ?? new Dictionary<string, object>(),
				inputFile is null ? request.Arguments : "fastqc",
				DateTime.UtcNow,
				null,
				null,
				JobStatus.QUEUED,
				string.Empty,
				0,
				null
			);

			db.Jobs.Add(job);
			if (inputFile is not null)
			{
				db.JobInputs.Add(new JobInput(Guid.NewGuid(), job.JobID, inputFile.FileID, "input"));
			}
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

		jobs.MapGet("/{id:guid}/outputs", async (
			Guid id,
			GenomixDbContext db,
			CancellationToken cancellationToken) =>
		{
			var outputs = await db.JobOutput
				.AsNoTracking()
				.Where(output => output.JobID == id)
				.Select(output => new JobOutputSummary(output.FileID, output.OutputName))
				.ToListAsync(cancellationToken);

			return Results.Ok(outputs);
		}).WithName("GetJobOutputs");

		jobs.MapGet("/{id:guid}/outputs/{fileId:guid}", async (
			Guid id,
			Guid fileId,
			GenomixDbContext db,
			CancellationToken cancellationToken) =>
		{
			var file = await db.JobOutput
				.AsNoTracking()
				.Where(output => output.JobID == id && output.FileID == fileId)
				.Select(output => output.File)
			.SingleOrDefaultAsync(cancellationToken);

			return file is null || !File.Exists(file.ServerPath)
				? (IResult)Results.NotFound()
				: Results.File(file.ServerPath, "application/octet-stream", file.OriginalFileName);
		}).WithName("DownloadJobOutput");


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
	Dictionary<string, object>? Parameters,
	Guid? InputFileID = null
);

public sealed record JobOutputSummary(Guid FileID, string OutputName);
