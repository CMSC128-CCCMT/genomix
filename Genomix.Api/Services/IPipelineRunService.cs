using Genomix.Core.Entities;

namespace Genomix.Api.Services;

public interface IPipelineRunService
{
	Task<PipelineRun> QueuePipelineRunAsync(
		Guid workflowId,
		Guid requesterId,
		CancellationToken cancellationToken);

	Task ProcessPipelineRunAsync(
		Guid pipelineRunId,
		CancellationToken cancellationToken);

	Task<IReadOnlyList<PipelineExecutionStep>> GetExecutionOrderAsync(
		Guid workflowId,
		CancellationToken cancellationToken);
}