namespace Genomix.Core.Entities;

public class WorkflowNode
{
	public Guid WorkflowNodeID { get; set; }
	public Guid WorkflowID { get; set; }
	public Guid ToolID { get; set; }
	public int PosX { get; set; }
	public int PosY { get; set; }
	public Workflow? Workflow { get; set; }
	public Tool? Tool { get; set; }


	public WorkflowNode (
		Guid workflowNodeID,
		Guid workflowID,
		Guid toolID,
		int posX,
		int posY
	)
	{
		WorkflowNodeID = workflowNodeID;
		WorkflowID = workflowID;
		ToolID = toolID;
		PosX = posX;
		PosY = posY;
	}
}