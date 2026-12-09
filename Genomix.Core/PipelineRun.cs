namespace Genomix.Core.Entities;

public enum PipelineRunStatus
{
	QUEUED,
	RUNNING,
	FINISHED,
	FAILED
}

public class PipelineRun
{
	public Guid PipelineRunID { get; set; }
	public Guid WorkflowID { get; set; }
	public Guid RequesterID { get; set; }
	public PipelineRunStatus Status { get; set; }
	public DateTime CreatedAt { get; set; }
	public DateTime? StartedAt { get; set; }
	public DateTime? FinishedAt { get; set; }
	public string? ErrorMessage { get; set; }

	public Workflow Workflow { get; set; } = null!;
	public UserAccount Requester { get; set; } = null!;

	public PipelineRun(
		Guid pipelineRunID,
		Guid workflowID,
		Guid requesterID,
		DateTime createdAt)
	{
		PipelineRunID = pipelineRunID;
		WorkflowID = workflowID;
		RequesterID = requesterID;
		Status = PipelineRunStatus.QUEUED;
		CreatedAt = createdAt;
	}
}
