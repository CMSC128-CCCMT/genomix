namespace Genomix.Core.Entities;

public enum Type
{
	TOOL,
	INPUT
}

public class WorkflowNode
{
	public Type Type { get; set; }
	public Guid WorkflowNodeID { get; set; }
	public Guid WorkflowID { get; set; }
	public Guid? ToolID { get; set; }
	public Guid? FileID { get; set; }
	public int PosX { get; set; }
	public int PosY { get; set; }

	public string? CommandOverride { get; set; }

	// for easy navigation
	public Workflow? Workflow { get; set; }
	public Tool? Tool { get; set; }
	public FileRecord? File { get; set; }


	public WorkflowNode (
		Type type,
		Guid workflowNodeID,
		Guid workflowID,
		Guid? toolID,
		Guid? fileID,
		int posX,
		int posY,
		string? commandOverride
	)
	{
		Type = type;
		WorkflowNodeID = workflowNodeID;
		WorkflowID = workflowID;
		ToolID = toolID;
		FileID = fileID;
		PosX = posX;
		PosY = posY;
		CommandOverride = commandOverride;
	}
}