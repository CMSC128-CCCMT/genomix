namespace Genomix.Core.Entities;


public enum InstallStatus
{
	NOT_INSTALLED,
	INSTALLING,
	INSTALLED,
	FAILED
}


public class Tool
{
	// primary and foreign keys
	public Guid ToolID { get; set; }

	// properties
	public string Name { get; set; }
	public string Description { get; set; }
	public string ImageDigest { get; set; }
	public string ImageReference { get; set; }
	public InstallStatus Status { get; set; }
	public DateTime InstalledAt { get; set; }
	public ICollection<Job> Jobs { get; set; }
	public List<string> InputFormats { get; set; }
	public List<string> OutputFormats { get; set; }
	public string Command { get; set; }
	public ICollection<WorkflowNode> WorkflowNodes { get; set; }

	public Tool(
		Guid toolID,
		string name,
		string description,
		string imageDigest,
		string imageReference,
		InstallStatus status,
		DateTime installedAt,
		List<string> inputFormats,
		List<string> outputFormats,
		string command
	)
	{
		ToolID = toolID;
		Name = name;
		Description = description;
		ImageDigest = imageDigest;
		ImageReference = imageReference;
		Status = status;
		InstalledAt = installedAt;
		Jobs = [];
		InputFormats = inputFormats;
		OutputFormats = outputFormats;
		Command = command;
		WorkflowNodes = [];
	}
}
