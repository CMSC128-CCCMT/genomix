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
				.Select(w => new WorkflowListSummary(
					w.WorkflowID,
					w.Name,
					w.CreatedAt,
					w.ModifiedAt
				))
				.ToListAsync(cancellationToken);
			
			return Results.Ok(results);
		}).WithName("GetWorkflows");


		// --->> GET endpoint at /api/workflows/<id> {g}
		workflows.MapGet("/{id:guid}", async (
			Guid id,
			GenomixDbContext db,
			CancellationToken cancellationToken
		) =>
		{
			var result = await db.Workflows
				.AsNoTracking()
				.Where(w => w.WorkflowID == id)
				.Select(w => new WorkflowSummary(
					w.WorkflowID,
					w.Name,
					w.CreatedAt,
					w.ModifiedAt,
					w.Nodes,
					w.Edges
				))
				.SingleOrDefaultAsync(cancellationToken);

			return result is null ? (IResult)Results.NotFound() : Results.Ok(result);
			
		}).WithName("GetWorkflowById");


		// --->> DELETE endpoint at /api/workflows/<id> {i}
		workflows.MapDelete("/{id:guid}", async (
			Guid id,
			GenomixDbContext db,
			CancellationToken cancellationToken
		) =>
		{
			var result = await db.Workflows
				.AsNoTracking()
				.Where(w => w.WorkflowID == id)
				.SingleOrDefaultAsync(cancellationToken);

			if (result is null)
			{
				return (IResult)Results.NotFound();
			}

			db.Workflows.Remove(result);
			await db.SaveChangesAsync();
			return Results.Ok(result);
			
		}).WithName("DeleteWorkflowById");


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

				if (!IsValidPortName(edgeDefinition.SourceOutputName)
					|| !IsValidPortName(edgeDefinition.DestinationInputName))
				{
					return Results.BadRequest(new { message = "Edges require valid source-output and destination-input port names." });
				}
			}

			if (request.EdgeDefinitions
				.GroupBy(edge => (edge.DestinationClientID, edge.DestinationInputName))
				.Any(group => group.Count() > 1))
			{
				return Results.BadRequest(new { message = "A node input port can only have one incoming edge." });
			}

			foreach (var nodeDefinition in request.NodeDefinitions)
			{
				if (nodeDefinition.Type == Genomix.Core.Entities.Type.TOOL
					&& (nodeDefinition.ToolID is null || nodeDefinition.FileID is not null))
				{
					return Results.BadRequest(new { message = "Tool nodes must reference a tool and cannot reference a file." });
				}

				if (nodeDefinition.Type == Genomix.Core.Entities.Type.INPUT
					&& nodeDefinition.ToolID is not null)
				{
					return Results.BadRequest(new { message = "Input nodes cannot reference a tool." });
				}
			}

			var toolIds = request.NodeDefinitions
				.Where(node => node.ToolID is not null)
				.Select(node => node.ToolID!.Value)
				.Distinct()
				.ToList();
			var toolsById = await db.Tools
				.AsNoTracking()
				.Where(tool => toolIds.Contains(tool.ToolID))
				.ToDictionaryAsync(tool => tool.ToolID, cancellationToken);
			if (toolsById.Count != toolIds.Count)
			{
				return Results.BadRequest(new { message = "One or more workflow tools were not found." });
			}

			var nodesByClientId = request.NodeDefinitions.ToDictionary(node => node.ClientID);
			foreach (var edge in request.EdgeDefinitions)
			{
				var source = nodesByClientId[edge.SourceClientID];
				var destination = nodesByClientId[edge.DestinationClientID];
				if (destination.Type != Genomix.Core.Entities.Type.TOOL)
				{
					return Results.BadRequest(new { message = "Workflow edges can only target tool input ports." });
				}

				if (source.Type == Genomix.Core.Entities.Type.INPUT)
				{
					if (edge.SourceOutputName != "output")
					{
						return Results.BadRequest(new { message = "Input nodes expose only the 'output' port." });
					}
				}
				else if (source.ToolID is not Guid sourceToolId
					|| !toolsById[sourceToolId].OutputPorts.Any(port => port.Id == edge.SourceOutputName))
				{
					return Results.BadRequest(new { message = $"Source output port '{edge.SourceOutputName}' is not declared by its tool." });
				}

				if (destination.ToolID is not Guid destinationToolId
					|| !toolsById[destinationToolId].InputPorts.Any(port => port.Id == edge.DestinationInputName))
				{
					return Results.BadRequest(new { message = $"Destination input port '{edge.DestinationInputName}' is not declared by its tool." });
				}

				if (source.Type == Genomix.Core.Entities.Type.TOOL
					&& source.ToolID is Guid sourceId
					&& destination.ToolID is Guid destinationId)
				{
					var sourcePort = toolsById[sourceId].OutputPorts.Single(port => port.Id == edge.SourceOutputName);
					var destinationPort = toolsById[destinationId].InputPorts.Single(port => port.Id == edge.DestinationInputName);
					if (sourcePort.Formats.Count > 0
						&& destinationPort.Formats.Count > 0
						&& !sourcePort.Formats.Intersect(destinationPort.Formats, StringComparer.OrdinalIgnoreCase).Any())
					{
						return Results.BadRequest(new { message = $"Output port '{sourcePort.Id}' and input port '{destinationPort.Id}' do not share a file format." });
					}
				}
			}

			var fileIds = request.NodeDefinitions
				.Where(node => node.FileID is not null)
				.Select(node => node.FileID!.Value)
				.Distinct()
				.ToList();
			if (await db.Files.CountAsync(file => fileIds.Contains(file.FileID), cancellationToken) != fileIds.Count)
			{
				return Results.BadRequest(new { message = "One or more input files were not found." });
			}

			var hasActiveRun = await db.PipelineRuns.AnyAsync(
				run => run.WorkflowID == request.WorkflowID
					&& (run.Status == PipelineRunStatus.QUEUED || run.Status == PipelineRunStatus.RUNNING),
				cancellationToken);
			if (hasActiveRun)
			{
				return Results.Conflict(new { message = "A workflow cannot be changed while one of its pipeline runs is active." });
			}

			var newNodes = request.NodeDefinitions.Select(nodeDefinition =>
				new WorkflowNode(
					type: nodeDefinition.Type,
					workflowNodeID: nodeIdsByClientId[nodeDefinition.ClientID],
					workflowID		: request.WorkflowID,
					toolID			: nodeDefinition.ToolID,
					fileID			: nodeDefinition.FileID,
					posX			: nodeDefinition.X,
					posY			: nodeDefinition.Y
				)
			).ToList();

			var newEdges = request.EdgeDefinitions.Select(edgeDefinition =>
				new WorkflowEdge(
					workflowEdgeID: Guid.NewGuid(),
					workflowID		: request.WorkflowID,
					sourceNodeID	: nodeIdsByClientId[edgeDefinition.SourceClientID],
					destinationNodeID: nodeIdsByClientId[edgeDefinition.DestinationClientID],
					sourceOutputName: edgeDefinition.SourceOutputName,
					destinationInputName: edgeDefinition.DestinationInputName
				)
			).ToList();

			var existingEdges = await db.WorkflowEdges
				.Where(edge => edge.WorkflowID == request.WorkflowID)
				.ToListAsync(cancellationToken);
			var existingNodes = await db.WorkflowNodes
				.Where(node => node.WorkflowID == request.WorkflowID)
				.ToListAsync(cancellationToken);

			db.WorkflowEdges.RemoveRange(existingEdges);
			db.WorkflowNodes.RemoveRange(existingNodes);
			workflow.Name = request.Name;
			workflow.ModifiedAt = DateTime.UtcNow;
			db.WorkflowNodes.AddRange(newNodes);
			db.WorkflowEdges.AddRange(newEdges);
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

	private static bool IsValidPortName(string portName) =>
		ToolPort.IsValidId(portName);
}


public sealed record WorkflowSummary(
	Guid WorkflowID,
	string Name,
	DateTime CreatedAt,
	DateTime ModifiedAt,
	ICollection<WorkflowNode> Nodes,
	ICollection<WorkflowEdge> Edges
);

public sealed record WorkflowListSummary(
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
	Genomix.Core.Entities.Type Type,
	Guid? ToolID,
	Guid? FileID,
	int X,
	int Y
);

public sealed record WorkflowEdgeDefinition(
	Guid SourceClientID,
	Guid DestinationClientID,
	string SourceOutputName,
	string DestinationInputName
);
