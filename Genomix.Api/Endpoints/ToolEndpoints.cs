using System.Text.RegularExpressions;
using Genomix.Core.Entities;
using Genomix.Infrastructure;
using Genomix.Api.Workers;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Api.Endpoints;

internal static class ToolEndpoints
{
	internal static IEndpointRouteBuilder MapToolEndpoints(this IEndpointRouteBuilder app)
	{
		var tools = app.MapGroup("/api/tools").WithTags("Tools");


		// --->> POST endpoint at /api/tools {i}
		tools.MapPost("", async (
			CreateToolRequest request,
			GenomixDbContext db,
			ToolInstallQueue installQueue,
			CancellationToken cancellationToken) =>
		{
			var name = request.Name?.Trim();
			var imageReference = request.ImageReference?.Trim();
			var command = request.Command?.Trim();
			if (string.IsNullOrWhiteSpace(name) || name.Length > 200 ||
				string.IsNullOrWhiteSpace(imageReference) || imageReference.Length > 500 ||
				string.IsNullOrWhiteSpace(command) || command.Length > 10000)
			{
				return Results.BadRequest(new { message = "Name (up to 200 characters), image reference (up to 500 characters), and command (up to 10000 characters) are required." });
			}

			if (!TryNormalizePorts(request.Inputs, "input", out var inputPorts, out var inputError))
			{
				return Results.BadRequest(new { message = inputError });
			}

			if (!TryNormalizePorts(request.Outputs, "output", out var outputPorts, out var outputError))
			{
				return Results.BadRequest(new { message = outputError });
			}

			var inputPortIds = inputPorts.Select(port => port.Id).ToHashSet(StringComparer.Ordinal);
			var unknownPlaceholder = Regex.Matches(command, @"\[\[([^\]]+)\]\]")
				.Select(match => match.Groups[1].Value)
				.FirstOrDefault(portId => !inputPortIds.Contains(portId));
			if (unknownPlaceholder is not null)
			{
				return Results.BadRequest(new { message = $"Command references undeclared input port '{unknownPlaceholder}'." });
			}

			var tool = new Tool(
				Guid.NewGuid(),
				name,
				request.Description?.Trim() ?? string.Empty,
				string.Empty,
				imageReference,
				InstallStatus.INSTALLING,
				DateTime.UtcNow,
				inputPorts,
				outputPorts,
				command);

			db.Tools.Add(tool);
			await db.SaveChangesAsync(cancellationToken);
			installQueue.Enqueue(tool.ToolID);

			return Results.Accepted($"/api/tools/{tool.ToolID}", ToSummary(tool));
		}).WithName("CreateTool");
		
		
		/*
		--->> GET endpoint at /api/tools/ {v}
		*/
		tools.MapGet("", async (GenomixDbContext db, CancellationToken cancellationToken) =>
		{
			var results = await db.Tools
				.AsNoTracking()
				.OrderBy(tool => tool.Name)
				.Select(tool => new ToolSummary(
					tool.ToolID,
					tool.Name,
					tool.Description,
					tool.ImageDigest,
					tool.ImageReference,
					tool.Status,
					tool.InstalledAt,
					tool.InputPorts,
					tool.OutputPorts))
				.ToListAsync(cancellationToken);

			return Results.Ok(results);
		}).WithName("GetTools");


		/*
		--->> GET endpoint at /api/tools/<tool_id> {y}
		*/
		tools.MapGet("/{id:guid}", async (Guid id, GenomixDbContext db, CancellationToken cancellationToken) =>
		{
			var result = await db.Tools
				.AsNoTracking()
				.Where(tool => tool.ToolID == id)
				.Select(tool => new ToolSummary(
					tool.ToolID,
					tool.Name,
					tool.Description,
					tool.ImageDigest,
					tool.ImageReference,
					tool.Status,
					tool.InstalledAt,
					tool.InputPorts,
					tool.OutputPorts))
				.SingleOrDefaultAsync(cancellationToken);

			return result is null ? (IResult)Results.NotFound() : Results.Ok(result);
		}).WithName("GetToolById");

		tools.MapPost("/{id:guid}/install", async (
			Guid id,
			GenomixDbContext db,
			ToolInstallQueue installQueue,
			CancellationToken cancellationToken) =>
		{
			var tool = await db.Tools.SingleOrDefaultAsync(
				item => item.ToolID == id,
				cancellationToken);
			if (tool is null)
			{
				return Results.NotFound(new { message = $"Tool {id} was not found." });
			}

			if (tool.Status == InstallStatus.INSTALLED)
			{
				return Results.Ok(ToSummary(tool));
			}

			if (tool.Status == InstallStatus.INSTALLING)
			{
				return Results.Accepted($"/api/tools/{id}", ToSummary(tool));
			}

			if (string.IsNullOrWhiteSpace(tool.ImageReference))
			{
				return Results.BadRequest(new { message = "The tool has no Docker image reference." });
			}

			tool.Status = InstallStatus.INSTALLING;
			tool.ImageDigest = string.Empty;
			await db.SaveChangesAsync(cancellationToken);
			installQueue.Enqueue(tool.ToolID);

			return Results.Accepted($"/api/tools/{id}", ToSummary(tool));
		}).WithName("InstallToolById");


		return app;
	}

	private static ToolSummary ToSummary(Tool tool) => new(
		tool.ToolID,
		tool.Name,
		tool.Description,
		tool.ImageDigest,
		tool.ImageReference,
		tool.Status,
		tool.InstalledAt,
		tool.InputPorts,
		tool.OutputPorts);

	private static bool TryNormalizePorts(
		List<ToolPort>? ports,
		string direction,
		out List<ToolPort> normalizedPorts,
		out string? error)
	{
		normalizedPorts = [];
		error = null;
		if (ports is null)
		{
			error = $"The {direction} ports must be a list.";
			return false;
		}

		var ids = new HashSet<string>(StringComparer.Ordinal);
		foreach (var port in ports)
		{
			if (port is null || !ToolPort.IsValidId(port.Id) || !ids.Add(port.Id))
			{
				error = $"Each {direction} port must have a unique ID containing only letters, numbers, underscores, or hyphens.";
				return false;
			}

			var label = port.Label?.Trim();
			if (string.IsNullOrWhiteSpace(label) || label.Length > 100)
			{
				error = $"Each {direction} port must have a label of 1 to 100 characters.";
				return false;
			}

			if (port.Formats is null)
			{
				error = $"The formats for {direction} port '{port.Id}' must be a list.";
				return false;
			}

			var formats = new List<string>(port.Formats.Count);
			foreach (var format in port.Formats)
			{
				var normalizedFormat = ToolPort.NormalizeFormat(format);
				if (normalizedFormat is null)
				{
					error = $"Format '{format}' on {direction} port '{port.Id}' is invalid.";
					return false;
				}

				if (formats.Contains(normalizedFormat, StringComparer.Ordinal))
				{
					error = $"Format '{format}' is duplicated on {direction} port '{port.Id}'.";
					return false;
				}

				formats.Add(normalizedFormat);
			}

			normalizedPorts.Add(new ToolPort(port.Id, label, formats));
		}

		return true;
	}
}

public sealed record CreateToolRequest(
	string Name,
	string ImageReference,
	string? Description,
	string Command,
	List<ToolPort> Inputs,
	List<ToolPort> Outputs
);

public sealed record ToolSummary(
	Guid ToolID,
	string Name,
	string Description,
	string ImageDigest,
	string ImageReference,
	InstallStatus Status,
	DateTime InstalledAt,
	List<ToolPort> Inputs,
	List<ToolPort> Outputs);
