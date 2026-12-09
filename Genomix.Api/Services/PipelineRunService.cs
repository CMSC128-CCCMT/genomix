using Genomix.Core.Entities;
using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;
using WorkflowNodeType = Genomix.Core.Entities.Type;

namespace Genomix.Api.Services;

public sealed class PipelineRunService : IPipelineRunService
{
	private readonly GenomixDbContext _db;
	private readonly JobCreationService _jobCreationService;

	public PipelineRunService(
		GenomixDbContext db,
		JobCreationService jobCreationService)
	{
		_db = db;
		_jobCreationService = jobCreationService;
	}

	public async Task<PipelineRun> QueuePipelineRunAsync(
		Guid workflowId,
		Guid requesterId,
		CancellationToken cancellationToken)
	{
		if (!await _db.Workflows.AnyAsync(
			workflow => workflow.WorkflowID == workflowId,
			cancellationToken))
		{
			throw new KeyNotFoundException($"Workflow {workflowId} was not found.");
		}

		if (!await _db.UserAccounts.AnyAsync(
			user => user.UserID == requesterId,
			cancellationToken))
		{
			throw new KeyNotFoundException($"Requester {requesterId} was not found.");
		}

		var plan = await GetExecutionOrderAsync(workflowId, cancellationToken);
		if (plan.Count == 0)
		{
			throw new InvalidOperationException("The workflow has no runnable tool nodes.");
		}

		var pipelineRun = new PipelineRun(
			Guid.NewGuid(),
			workflowId,
			requesterId,
			DateTime.UtcNow);

		_db.PipelineRuns.Add(pipelineRun);
		await _db.SaveChangesAsync(cancellationToken);
		return pipelineRun;
	}

	public async Task ProcessPipelineRunAsync(
		Guid pipelineRunId,
		CancellationToken cancellationToken)
	{
		var pipelineRun = await _db.PipelineRuns.SingleOrDefaultAsync(
			run => run.PipelineRunID == pipelineRunId,
			cancellationToken);

		if (pipelineRun is null)
		{
			throw new KeyNotFoundException($"Pipeline run {pipelineRunId} was not found.");
		}

		if (pipelineRun.Status is PipelineRunStatus.FINISHED or PipelineRunStatus.FAILED)
		{
			return;
		}

		pipelineRun.Status = PipelineRunStatus.RUNNING;
		pipelineRun.StartedAt ??= DateTime.UtcNow;
		await _db.SaveChangesAsync(cancellationToken);

		try
		{
			var executionOrder = await GetExecutionOrderAsync(
				pipelineRun.WorkflowID,
				cancellationToken);

			foreach (var step in executionOrder)
			{
				var existingJob = await _db.Jobs
					.AsNoTracking()
					.Where(job =>
						job.PipelineRunID == pipelineRun.PipelineRunID
						&& job.WorkflowNodeID == step.Node.WorkflowNodeID)
					.Select(job => new { job.JobID })
					.SingleOrDefaultAsync(cancellationToken);

				Guid jobId;
				if (existingJob is not null)
				{
					jobId = existingJob.JobID;
				}
				else
				{
					var inputs = await ResolveInputsAsync(
						pipelineRun.PipelineRunID,
						step,
						cancellationToken);
					var job = await _jobCreationService.QueueWorkflowNodeAsync(
						pipelineRun.RequesterID,
						step.Node.WorkflowNodeID,
						inputs,
						pipelineRun.PipelineRunID,
						cancellationToken);
					jobId = job.JobID;
				}

				await WaitForJobAsync(jobId, cancellationToken);
			}

			pipelineRun.Status = PipelineRunStatus.FINISHED;
			pipelineRun.FinishedAt = DateTime.UtcNow;
			pipelineRun.ErrorMessage = null;
			await _db.SaveChangesAsync(cancellationToken);
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception exception)
		{
			pipelineRun.Status = PipelineRunStatus.FAILED;
			pipelineRun.FinishedAt = DateTime.UtcNow;
			pipelineRun.ErrorMessage = exception.Message;
			await _db.SaveChangesAsync(CancellationToken.None);
			throw;
		}
	}

	public async Task<IReadOnlyList<PipelineExecutionStep>> GetExecutionOrderAsync(
		Guid workflowId,
		CancellationToken cancellationToken)
	{
		var workflow = await _db.Workflows
			.AsNoTracking()
			.AsSplitQuery()
			.Include(x => x.Nodes)
			.Include(x => x.Edges)
			.SingleOrDefaultAsync(x => x.WorkflowID == workflowId, cancellationToken);

		if (workflow is null)
		{
			throw new KeyNotFoundException($"Workflow {workflowId} was not found.");
		}

		return SortTopologically(workflow.Nodes, workflow.Edges);
	}

	public static IReadOnlyList<PipelineExecutionStep> SortTopologically(
		IEnumerable<WorkflowNode> nodes,
		IEnumerable<WorkflowEdge> edges)
	{
		var nodesById = nodes.ToDictionary(node => node.WorkflowNodeID);
		foreach (var node in nodesById.Values)
		{
			if (node.Type == WorkflowNodeType.TOOL && (node.ToolID is null || node.FileID is not null))
			{
				throw new InvalidOperationException(
					$"Tool node {node.WorkflowNodeID} must reference a tool and cannot reference a file.");
			}

			if (node.Type == WorkflowNodeType.INPUT && node.ToolID is not null)
			{
				throw new InvalidOperationException(
					$"Input node {node.WorkflowNodeID} cannot reference a tool.");
			}

			if (node.Type is not WorkflowNodeType.TOOL and not WorkflowNodeType.INPUT)
			{
				throw new InvalidOperationException(
					$"Workflow node {node.WorkflowNodeID} has an unsupported type.");
			}
		}

		var outgoingEdges = nodesById.Keys.ToDictionary(
			nodeId => nodeId,
			_ => new HashSet<Guid>());
		var incomingEdges = nodesById.Keys.ToDictionary(
			nodeId => nodeId,
			_ => new List<WorkflowEdge>());
		var inDegree = nodesById.Keys.ToDictionary(nodeId => nodeId, _ => 0);

		foreach (var edge in edges)
		{
			if (!outgoingEdges.TryGetValue(edge.SourceNodeID, out var destinations)
				|| !inDegree.ContainsKey(edge.DestinationNodeID))
			{
				throw new InvalidOperationException(
					$"Workflow edge {edge.WorkflowEdgeID} references a node outside the workflow.");
			}

			if (nodesById[edge.DestinationNodeID].Type == WorkflowNodeType.INPUT)
			{
				throw new InvalidOperationException(
					$"Workflow edge {edge.WorkflowEdgeID} cannot target an input node.");
			}

			if (!IsValidPortName(edge.SourceOutputName)
				|| !IsValidPortName(edge.DestinationInputName))
			{
				throw new InvalidOperationException(
					$"Workflow edge {edge.WorkflowEdgeID} has an invalid or missing port name.");
			}

			if (incomingEdges[edge.DestinationNodeID]
				.Any(existing => existing.DestinationInputName == edge.DestinationInputName))
			{
				throw new InvalidOperationException(
					$"Node {edge.DestinationNodeID} has multiple connections for input '{edge.DestinationInputName}'.");
			}

			var sourceNode = nodesById[edge.SourceNodeID];
			if (sourceNode.Type == WorkflowNodeType.INPUT && sourceNode.FileID is null)
			{
				throw new InvalidOperationException(
					$"Input node {sourceNode.WorkflowNodeID} has no file assigned.");
			}

			incomingEdges[edge.DestinationNodeID].Add(edge);
			if (destinations.Add(edge.DestinationNodeID))
			{
				inDegree[edge.DestinationNodeID]++;
			}
		}

		var readyNodes = new PriorityQueue<Guid, Guid>();
		foreach (var (nodeId, degree) in inDegree)
		{
			if (degree == 0)
			{
				readyNodes.Enqueue(nodeId, nodeId);
			}
		}

		var orderedNodes = new List<WorkflowNode>(nodesById.Count);
		while (readyNodes.TryDequeue(out var nodeId, out _))
		{
			orderedNodes.Add(nodesById[nodeId]);

			foreach (var destinationNodeId in outgoingEdges[nodeId])
			{
				inDegree[destinationNodeId]--;
				if (inDegree[destinationNodeId] == 0)
				{
					readyNodes.Enqueue(destinationNodeId, destinationNodeId);
				}
			}
		}

		if (orderedNodes.Count != nodesById.Count)
		{
			throw new InvalidOperationException(
				$"Workflow contains a cycle; only {orderedNodes.Count} of {nodesById.Count} nodes can be ordered.");
		}

		return orderedNodes
			.Where(node => node.Type == WorkflowNodeType.TOOL)
			.Select(node =>
			{
				return new PipelineExecutionStep(
					node,
					incomingEdges[node.WorkflowNodeID]
						.OrderBy(edge => edge.DestinationInputName, StringComparer.Ordinal)
						.Select(edge =>
						{
							var source = nodesById[edge.SourceNodeID];
							return new PipelineInputBinding(
								edge.DestinationInputName,
								source.WorkflowNodeID,
								source.FileID,
								source.Type == WorkflowNodeType.TOOL ? edge.SourceOutputName : null);
						})
						.ToList());
			})
			.ToList();
	}

	private static bool IsValidPortName(string portName) =>
		!string.IsNullOrWhiteSpace(portName)
		&& portName.Length <= 100
		&& char.IsAsciiLetterOrDigit(portName[0])
		&& portName.All(character =>
			char.IsAsciiLetterOrDigit(character) || character is '_' or '-');

	private async Task<IReadOnlyCollection<JobInputFile>> ResolveInputsAsync(
		Guid pipelineRunId,
		PipelineExecutionStep step,
		CancellationToken cancellationToken)
	{
		var inputs = new List<JobInputFile>(step.Inputs.Count);
		foreach (var binding in step.Inputs)
		{
			var fileId = binding.FileID;
			if (fileId is null)
			{
				var upstreamJobOutput = await _db.JobOutputs
					.AsNoTracking()
					.Where(output =>
						output.Job.PipelineRunID == pipelineRunId
						&& output.Job.WorkflowNodeID == binding.SourceNodeID
						&& output.OutputName == binding.SourceOutputName)
					.Select(output => (Guid?)output.FileID)
					.SingleOrDefaultAsync(cancellationToken);

				if (upstreamJobOutput is null)
				{
					throw new InvalidOperationException(
						$"Predecessor node {binding.SourceNodeID} did not produce output '{binding.SourceOutputName}'.");
				}

				fileId = upstreamJobOutput;
			}

			inputs.Add(new JobInputFile(binding.InputName, fileId.Value));
		}

		return inputs;
	}

	private async Task WaitForJobAsync(Guid jobId, CancellationToken cancellationToken)
	{
		while (true)
		{
			var jobState = await _db.Jobs
				.AsNoTracking()
				.Where(job => job.JobID == jobId)
				.Select(job => new { job.Status, job.ErrorMessage, job.ExitCode })
				.SingleOrDefaultAsync(cancellationToken);

			if (jobState is null)
			{
				throw new KeyNotFoundException($"Pipeline job {jobId} was not found.");
			}

			if (jobState.Status == JobStatus.FINISHED)
			{
				return;
			}

			if (jobState.Status == JobStatus.FAILED)
			{
				throw new InvalidOperationException(
					$"Pipeline job {jobId} failed with exit code {jobState.ExitCode}: {jobState.ErrorMessage}");
			}

			await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
		}
	}
}

public sealed record PipelineExecutionStep(
	WorkflowNode Node,
	IReadOnlyList<PipelineInputBinding> Inputs
);

public sealed record PipelineInputBinding(
	string InputName,
	Guid SourceNodeID,
	Guid? FileID,
	string? SourceOutputName
);
