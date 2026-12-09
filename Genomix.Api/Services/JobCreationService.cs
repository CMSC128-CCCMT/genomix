using Genomix.Core.Entities;
using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;
using WorkflowNodeType = Genomix.Core.Entities.Type;

namespace Genomix.Api.Services;

public sealed class JobCreationService
{
	private readonly GenomixDbContext _db;

	public JobCreationService(GenomixDbContext db)
	{
		_db = db;
	}

	public async Task<Job> QueueWorkflowNodeAsync(
		Guid requesterId,
		Guid workflowNodeId,
		IReadOnlyCollection<JobInputFile> inputFiles,
		Guid? pipelineRunId,
		CancellationToken cancellationToken)
	{
		if (!await _db.UserAccounts.AnyAsync(
			user => user.UserID == requesterId,
			cancellationToken))
		{
			throw new KeyNotFoundException($"Requester {requesterId} was not found.");
		}

		var node = await _db.WorkflowNodes
			.Include(candidate => candidate.Tool)
			.SingleOrDefaultAsync(
				candidate => candidate.WorkflowNodeID == workflowNodeId,
				cancellationToken);

		if (node is null)
		{
			throw new KeyNotFoundException($"Workflow node {workflowNodeId} was not found.");
		}

		if (node.Type != WorkflowNodeType.TOOL || node.Tool is null)
		{
			throw new InvalidOperationException(
				$"Workflow node {workflowNodeId} is not a runnable tool node.");
		}

		if (pipelineRunId is Guid runId
			&& !await _db.PipelineRuns.AnyAsync(
				run => run.PipelineRunID == runId && run.RequesterID == requesterId,
				cancellationToken))
		{
			throw new KeyNotFoundException($"Pipeline run {runId} was not found.");
		}

		var inputs = inputFiles.ToList();
		if (inputs.Any(input => !IsValidPortName(input.InputName))
			|| inputs.Select(input => input.InputName).Distinct(StringComparer.Ordinal).Count() != inputs.Count)
		{
			throw new ArgumentException("Job inputs must have unique, valid input port names.", nameof(inputFiles));
		}

		var fileIds = inputs.Select(input => input.FileID).Distinct().ToList();
		var existingFileIds = await _db.Files
			.Where(file => fileIds.Contains(file.FileID))
			.Select(file => file.FileID)
			.ToListAsync(cancellationToken);
		var existingFileIdSet = existingFileIds.ToHashSet();
		if (fileIds.Any(fileId => !existingFileIdSet.Contains(fileId)))
		{
			throw new KeyNotFoundException("One or more job input files were not found.");
		}

		var command = string.IsNullOrWhiteSpace(node.CommandOverride)
			? node.Tool.Command
			: node.CommandOverride;
		var job = new Job(
			jobID: Guid.NewGuid(),
			requesterID: requesterId,
			toolID: node.Tool.ToolID,
			parameters: new Dictionary<string, object>(),
			commandBody: command,
			createdAt: DateTime.UtcNow,
			startedAt: null,
			finishedAt: null,
			status: JobStatus.QUEUED,
			containerID: string.Empty,
			exitCode: 0,
			errorMessage: null,
			pipelineRunID: pipelineRunId,
			workflowNodeID: node.WorkflowNodeID);

		foreach (var input in inputs)
		{
			job.Inputs.Add(new JobInput(
				Guid.NewGuid(),
				job.JobID,
				input.FileID,
				input.InputName));
		}

		_db.Jobs.Add(job);
		await _db.SaveChangesAsync(cancellationToken);
		return job;
	}

	private static bool IsValidPortName(string portName) =>
		!string.IsNullOrWhiteSpace(portName)
		&& portName.Length <= 100
		&& char.IsAsciiLetterOrDigit(portName[0])
		&& portName.All(character =>
			char.IsAsciiLetterOrDigit(character) || character is '_' or '-');
}

public sealed record JobInputFile(string InputName, Guid FileID);
