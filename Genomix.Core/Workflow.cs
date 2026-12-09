namespace Genomix.Core.Entities;

public class Workflow
{
	public Guid WorkflowID { get; set; }
	public string Name { get; set; }
	public ICollection<WorkflowNode> Nodes { get; set; }
	public ICollection<WorkflowEdge> Edges { get; set; }
	public DateTime CreatedAt { get; set; }
	public DateTime ModifiedAt { get; set; }


	public Workflow(
		Guid workflowID, 
		string name,
		DateTime createdAt,
		DateTime modifiedAt
	)
	{
		WorkflowID = workflowID;
		Name = name;
		CreatedAt = createdAt;
		ModifiedAt = modifiedAt;
		Nodes = [];
		Edges = [];
	}
}