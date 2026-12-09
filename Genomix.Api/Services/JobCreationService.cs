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

		if (node.Tool.Status != InstallStatus.INSTALLED)
		{
			throw new InvalidOperationException(
				$"Tool {node.Tool.Name} is not installed and cannot run.");
		}

		if (pipelineRunId is Guid runId
			&& !await _db.PipelineRuns.AnyAsync(
				run => run.PipelineRunID == runId && run.RequesterID == requesterId,
				cancellationToken))
		{
			throw new KeyNotFoundException($"Pipeline run {runId} was not found.");
		}

		var inputs = inputFiles.ToList();
		if (inputs.Any(input => !ToolPort.IsValidId(input.InputName))
			|| inputs.Select(input => input.InputName).Distinct(StringComparer.Ordinal).Count() != inputs.Count)
		{
			throw new ArgumentException("Job inputs must have unique, valid input port names.", nameof(inputFiles));
		}

		var inputPortsById = node.Tool.InputPorts.ToDictionary(port => port.Id, StringComparer.Ordinal);
		var missingPorts = node.Tool.InputPorts
			.Where(port => inputs.All(input => input.InputName != port.Id))
			.Select(port => port.Id)
			.ToList();
		if (missingPorts.Count > 0)
		{
			throw new InvalidOperationException(
				$"Required input ports are missing: {string.Join(", ", missingPorts)}.");
		}

		if (inputs.Any(input => !inputPortsById.ContainsKey(input.InputName)))
		{
			throw new ArgumentException("One or more job inputs do not match a declared tool input port.", nameof(inputFiles));
		}

		var fileIds = inputs.Select(input => input.FileID).Distinct().ToList();
		var filesById = await _db.Files
			.Where(file => fileIds.Contains(file.FileID))
			.ToDictionaryAsync(file => file.FileID, cancellationToken);
		if (fileIds.Any(fileId => !filesById.ContainsKey(fileId)))
		{
			throw new KeyNotFoundException("One or more job input files were not found.");
		}

		foreach (var input in inputs)
		{
			var file = filesById[input.FileID];
			var port = inputPortsById[input.InputName];
			if (!port.AcceptsFileName(file.OriginalFileName))
			{
				throw new InvalidOperationException(
					$"Input file '{file.OriginalFileName}' is not an allowed format for port '{port.Id}'.");
			}
		}

		var job = new Job(
			jobID: Guid.NewGuid(),
			requesterID: requesterId,
			toolID: node.Tool.ToolID,
			parameters: new Dictionary<string, object>(),
			commandBody: node.Tool.Command,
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

}

public sealed record JobInputFile(string InputName, Guid FileID);
