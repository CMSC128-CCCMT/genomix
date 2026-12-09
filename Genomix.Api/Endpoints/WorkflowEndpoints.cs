using Genomix.Core.Entities;
using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Api.Endpoints;

internal static class WorkflowEndpoints
{
	internal static IEndpointRouteBuilder MapWorkflowEndpoints(this IEndpointRouteBuilder app)
	{
		var workflows = app.MapGroup("/api/workflows").WithTags("Workflows");

		// --->> GET endpoint at /api/workflows {g}
		workflows.MapGet("", async (
			GenomixDbContext db,
			CancellationToken cancellationToken
		) =>
		{
			var results = await db.Workflows
				.AsNoTracking()
				.OrderBy(workflow => workflow.CreatedAt)
				.Select(w => new WorkflowSummary(
					w.WorkflowID,
					w.Name,
					w.CreatedAt,
					w.ModifiedAt
				))
				.ToListAsync(cancellationToken);
			
			return Results.Ok(results);
		}).WithName("GetWorkflows");


		// --->> POST endpoint at /api/workflows {r}
		workflows.MapPost("", async (
			CreateWorkflowRequest request,
			GenomixDbContext db,
			CancellationToken cancellationToken
		) =>
		{
			var newID = Guid.NewGuid();
			var workflow = new Workflow(
				newID,
				request.Name,
				DateTime.Now,
				DateTime.Now
			);

			db.Workflows.Add(workflow);
			await db.SaveChangesAsync();

			return Results.Accepted(
				$"/api/workflows/{newID}",
				new { newID, request.Name, DateTime.Now }
			);
		}).WithName("CreateWorkflow");


		// --->> POST endpoint at /api/workflows/save {o}
		/*
		notes: 
		- this endpoint saves the ENTIRE graph passed into it
		- nodes and edges must be marked and linked together with 
		temporary client IDs, which will be replaced by real IDs here
		- this endpoint creates new nodes and edges in the DB for every
		save, for consistency
		*/
		workflows.MapPost("/save", async (
			SaveWorkflowRequest request,
			GenomixDbContext db,
			CancellationToken cancellationToken
		) =>
		{
			// get the workflow; if null, return a NotFound Result
			var workflow = await db.Workflows.
				FirstOrDefaultAsync(
					x => x.WorkflowID == request.WorkflowID,
					cancellationToken
				);

			if (workflow == null)
			{
				return Results.NotFound(new { message = "Workflow with given WorkflowID not found." });
			}

			// attempt to generate new node IDs for each temp client ID
			var nodeIdsByClientId = new Dictionary<Guid, Guid>();
			foreach (var nodeDefinition in request.NodeDefinitions)
			{
				if (!nodeIdsByClientId.TryAdd(nodeDefinition.ClientID, Guid.NewGuid()))
				{
					return Results.BadRequest(new { message = $"Duplicate node client ID: {nodeDefinition.ClientID}." });
				}
			}

			// return a bad request if one of the edges reference a client
			// ID that doesnt exist
			foreach (var edgeDefinition in request.EdgeDefinitions)
			{
				if (!nodeIdsByClientId.ContainsKey(edgeDefinition.SourceClientID)
					|| !nodeIdsByClientId.ContainsKey(edgeDefinition.DestinationClientID))
				{
					return Results.BadRequest(new { message = "An edge references a node client ID that was not submitted." });
				}
			}
			
			// create new WorkflowNode for every item in nodeDefinitions
			var newNodes = request.NodeDefinitions.Select(nodeDefinition =>
				new WorkflowNode(
					type: Genomix.Core.Entities.Type.TOOL,
					workflowNodeID: nodeIdsByClientId[nodeDefinition.ClientID],
					workflowID		: request.WorkflowID,
					toolID			: nodeDefinition.ToolID,
					fileID			: null,
					posX			: nodeDefinition.X,
					posY			: nodeDefinition.Y,
					commandOverride: null
				)
			).ToList();

			// create new WorkflowEdge for every item in edgeDefinitions
			var newEdges = request.EdgeDefinitions.Select(edgeDefinition =>
				new WorkflowEdge(
					workflowEdgeID: Guid.NewGuid(),
					workflowID		: request.WorkflowID,
					sourceNodeID	: nodeIdsByClientId[edgeDefinition.SourceClientID],
					destinationNodeID: nodeIdsByClientId[edgeDefinition.DestinationClientID]
				)
			).ToList();

			// save the name as well, and mark it as modified now
			workflow.Name = request.Name;
			workflow.ModifiedAt = DateTime.Now;
			db.WorkflowNodes.AddRange(newNodes);
			db.WorkflowEdges.AddRange(newEdges);

			// save to db then return
			await db.SaveChangesAsync(cancellationToken);

			return Results.Ok(new
			{
				request.WorkflowID,
				Nodes = request.NodeDefinitions.Select(nodeDefinition => new
				{
					nodeDefinition.ClientID,
					WorkflowNodeID = nodeIdsByClientId[nodeDefinition.ClientID]
				})
			});
		}).WithName("SaveWorkflow");


		return app;
	}
}


public sealed record WorkflowSummary(
	Guid WorkflowID,
	string Name,
	DateTime CreatedAt,
	DateTime ModifiedAt
);


public sealed record CreateWorkflowRequest(
	string Name
);

public sealed record SaveWorkflowRequest(
	Guid WorkflowID,
	string Name,
	List<WorkflowNodeDefinition> NodeDefinitions,
	List<WorkflowEdgeDefinition> EdgeDefinitions
);

public sealed record WorkflowNodeDefinition(
	Guid ClientID,
	Guid ToolID,
	int X,
	int Y
);

public sealed record WorkflowEdgeDefinition(
	Guid SourceClientID,
	Guid DestinationClientID
);
