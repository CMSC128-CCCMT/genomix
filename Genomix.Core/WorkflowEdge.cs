namespace Genomix.Core.Entities;

public class WorkflowEdge
{
	public Guid WorkflowEdgeID { get; set; }
	public Guid WorkflowID { get; set; }
	public Guid SourceNodeID { get; set; }
	public Guid DestinationNodeID { get; set; }
	public WorkflowNode Source { get; set; } = null!;
	public WorkflowNode Destination { get; set; } = null!;
	public Workflow? Workflow { get; set; }


	public WorkflowEdge (
		Guid workflowEdgeID,
		Guid workflowID,
		Guid sourceNodeID,
		Guid destinationNodeID
	)
	{
		WorkflowEdgeID = workflowEdgeID;
		WorkflowID = workflowID;
		SourceNodeID = sourceNodeID;
		DestinationNodeID = destinationNodeID;
	}
}