using Genomix.Api.Services;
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
		--->> POST endpoint at /api/jobs/run_node {i}
		*/
		jobs.MapPost("/run_node", async (
			RunNodeRequest request,
			JobCreationService jobCreationService,
			CancellationToken cancellationToken
		) =>
		{
			try
			{
				var job = await jobCreationService.QueueWorkflowNodeAsync(
					request.RequesterID,
					request.WorkflowNodeID,
					(request.Inputs ?? []).Select(input =>
						new JobInputFile(input.InputName, input.FileID)).ToList(),
					pipelineRunId: null,
					cancellationToken);

				return Results.Accepted(
					$"/api/jobs/{job.JobID}",
					new { job.JobID, job.Status, job.CreatedAt });
			}
			catch (KeyNotFoundException exception)
			{
				return Results.NotFound(new { message = exception.Message });
			}
			catch (ArgumentException exception)
			{
				return Results.BadRequest(new { message = exception.Message });
			}
			catch (InvalidOperationException exception)
			{
				return Results.Conflict(new { message = exception.Message });
			}
		}).WithName("RunWorkflowNode");

		
		/*
		--->> POST endpoint at /api/jobs/run_pipeline {i}
		*/
		jobs.MapPost("/run_pipeline", async (
			RunPipelineRequest request,
			IPipelineRunService pipelineRunService,
			CancellationToken cancellationToken
		) =>
		{
			try
			{
				var run = await pipelineRunService.QueuePipelineRunAsync(
					request.WorkflowID,
					request.RequesterID,
					cancellationToken);

				return Results.Accepted(
					$"/api/jobs/run_pipeline/{run.PipelineRunID}",
					new { run.PipelineRunID, run.WorkflowID, run.Status, run.CreatedAt });
			}
			catch (KeyNotFoundException exception)
			{
				return Results.NotFound(new { message = exception.Message });
			}
			catch (InvalidOperationException exception)
			{
				return Results.BadRequest(new { message = exception.Message });
			}
		}).WithName("RunWorkflowPipeline");


		jobs.MapGet("/run_pipeline/{id:guid}", async (
			Guid id,
			GenomixDbContext db,
			CancellationToken cancellationToken
		) =>
		{
			var result = await db.PipelineRuns
				.AsNoTracking()
				.Where(run => run.PipelineRunID == id)
				.Select(run => new PipelineRunSummary(
					run.PipelineRunID,
					run.WorkflowID,
					run.RequesterID,
					run.Status,
					run.CreatedAt,
					run.StartedAt,
					run.FinishedAt,
					run.ErrorMessage))
				.SingleOrDefaultAsync(cancellationToken);

			return result is null ? (IResult)Results.NotFound() : Results.Ok(result);
		}).WithName("GetPipelineRunById");

		jobs.MapGet("/run_pipeline/{id:guid}/outputs", async (
			Guid id, GenomixDbContext db, CancellationToken cancellationToken) =>
		{
			var outputs = await db.JobOutputs
				.AsNoTracking()
				.Where(output => output.Job.PipelineRunID == id)
				.Select(output => new { output.File.FileID, output.File.OriginalFileName })
				.ToListAsync(cancellationToken);
			return Results.Ok(outputs);
		}).WithName("GetPipelineRunOutputs");



		/*
		--->> POST endpoint at /api/jobs  {gray}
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

public sealed record RunPipelineRequest(
	Guid RequesterID,
	Guid WorkflowID
);


public sealed record RunNodeRequest(
	Guid RequesterID,
	Guid WorkflowNodeID,
	List<RunNodeInputRequest>? Inputs
);

public sealed record RunNodeInputRequest(
	string InputName,
	Guid FileID
);

public sealed record PipelineRunSummary(
	Guid PipelineRunID,
	Guid WorkflowID,
	Guid RequesterID,
	PipelineRunStatus Status,
	DateTime CreatedAt,
	DateTime? StartedAt,
	DateTime? FinishedAt,
	string? ErrorMessage
);

