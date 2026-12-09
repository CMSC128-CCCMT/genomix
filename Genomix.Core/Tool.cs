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
	public List<ToolPort> InputPorts { get; set; }
	public List<ToolPort> OutputPorts { get; set; }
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
		List<ToolPort> inputPorts,
		List<ToolPort> outputPorts,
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
		InputPorts = inputPorts;
		OutputPorts = outputPorts;
		Command = command;
		WorkflowNodes = [];
	}
}
