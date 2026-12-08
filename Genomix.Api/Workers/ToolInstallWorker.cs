using System.Threading.Channels;
using Docker.DotNet;
using Docker.DotNet.Models;
using Genomix.Core.Entities;
using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Api.Workers;

public sealed class ToolInstallQueue
{
	private readonly Channel<Guid> _toolIds = Channel.CreateUnbounded<Guid>();

	public void Enqueue(Guid toolId) => _toolIds.Writer.TryWrite(toolId);

	public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken cancellationToken) =>
		_toolIds.Reader.ReadAllAsync(cancellationToken);
}

public sealed class ToolInstallWorker : BackgroundService
{
	private readonly ToolInstallQueue _queue;
	private readonly IServiceScopeFactory _scopeFactory;
	private readonly ILogger<ToolInstallWorker> _logger;

	public ToolInstallWorker(
		ToolInstallQueue queue,
		IServiceScopeFactory scopeFactory,
		ILogger<ToolInstallWorker> logger)
	{
		_queue = queue;
		_scopeFactory = scopeFactory;
		_logger = logger;
	}

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		await using (var scope = _scopeFactory.CreateAsyncScope())
		{
			var db = scope.ServiceProvider.GetRequiredService<GenomixDbContext>();
			var pendingToolIds = await db.Tools
				.Where(tool => tool.Status == InstallStatus.INSTALLING)
				.Select(tool => tool.ToolID)
				.ToListAsync(stoppingToken);

			foreach (var toolId in pendingToolIds)
			{
				_queue.Enqueue(toolId);
			}
		}

		await foreach (var toolId in _queue.ReadAllAsync(stoppingToken))
		{
			await InstallAsync(toolId, stoppingToken);
		}
	}

	private async Task InstallAsync(Guid toolId, CancellationToken cancellationToken)
	{
		await using var scope = _scopeFactory.CreateAsyncScope();
		var db = scope.ServiceProvider.GetRequiredService<GenomixDbContext>();
		var tool = await db.Tools.SingleOrDefaultAsync(item => item.ToolID == toolId, cancellationToken);
		if (tool is null)
		{
			return;
		}

		try
		{
			using var dockerClient = new DockerClientBuilder().Build();
			await dockerClient.Images.CreateImageAsync(
				new ImagesCreateParameters { FromImage = tool.ImageReference },
				authConfig: null,
				progress: new Progress<JSONMessage>(_ => { }),
				cancellationToken);

			var image = await dockerClient.Images.InspectImageAsync(tool.ImageReference, cancellationToken);
			tool.ImageDigest = image.RepoDigests?.FirstOrDefault() ?? image.ID;
			tool.Status = InstallStatus.INSTALLED;
			tool.InstalledAt = DateTime.UtcNow;
			await db.SaveChangesAsync(cancellationToken);
		}
		catch (Exception exception)
		{
			tool.Status = InstallStatus.FAILED;
			await db.SaveChangesAsync(CancellationToken.None);
			_logger.LogError(exception, "Tool {ToolId} image installation failed", toolId);
		}
	}
}
