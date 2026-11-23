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
	public ICollection<Job> Jobs { get; set; } = new List<Job>();

	public Tool(
		Guid toolID,
		string name,
		string description,
		string imageDigest,
		string imageReference,
		InstallStatus status,
		DateTime installedAt
	)
	{
		ToolID = toolID;
		Name = name;
		Description = description;
		ImageDigest = imageDigest;
		ImageReference = imageReference;
		Status = status;
		InstalledAt = installedAt;
	}
}
