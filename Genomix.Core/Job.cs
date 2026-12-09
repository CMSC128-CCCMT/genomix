namespace Genomix.Core.Entities;

public enum JobStatus
{
	QUEUED,
	RUNNING,
	FINISHED,
	FAILED
}

public class Job
{
	// primary and foreign keys
	public Guid JobID { get; set; }
	public Guid RequesterID { get; set; }
	public Guid ToolID { get; set; }
	public Guid? PipelineRunID { get; set; }
	public Guid? WorkflowNodeID { get; set; }

	// properties
	public Dictionary<string, object> Parameters { get; set; }
	public string CommandBody { get; set; }
	public DateTime CreatedAt { get; set; }
	public DateTime? StartedAt { get; set; }
	public DateTime? FinishedAt { get; set; }
	public JobStatus Status { get; set; }
	public string ContainerID { get; set; }
	public int ExitCode { get; set; }
	public string? ErrorMessage { get; set; }

	public UserAccount Requester { get; set; } = null!;
	public Tool Tool { get; set; } = null!;
	public PipelineRun? PipelineRun { get; set; }
	public WorkflowNode? WorkflowNode { get; set; }
	public ICollection<JobInput> Inputs { get; set; } = new List<JobInput>();
	public ICollection<JobOutput> Outputs { get; set; } = new List<JobOutput>();
	public ICollection<FileRecord> ProducedFiles { get; set; } = new List<FileRecord>();


	public Job(
		Guid jobID,
		Guid requesterID,
		Guid toolID,
		Dictionary<string, object> parameters,
		string commandBody,
		DateTime createdAt,
		DateTime? startedAt,
		DateTime? finishedAt,
		JobStatus status,
		string containerID,
		int exitCode,
		string? errorMessage,
		Guid? pipelineRunID = null,
		Guid? workflowNodeID = null
	)
	{
		JobID = jobID;
		RequesterID = requesterID;
		ToolID = toolID;
		Parameters = parameters;
		CommandBody = commandBody;
		CreatedAt = createdAt;
		StartedAt = startedAt;
		FinishedAt = finishedAt;
		Status = status;
		ContainerID = containerID;
		ExitCode = exitCode;
		ErrorMessage = errorMessage;
		PipelineRunID = pipelineRunID;
		WorkflowNodeID = workflowNodeID;
	}
}
