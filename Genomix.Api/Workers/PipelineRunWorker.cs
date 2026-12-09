using Genomix.Api.Services;
using Genomix.Core.Entities;
using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Api.Workers;

public sealed class PipelineRunWorker : BackgroundService
{
	private readonly IServiceScopeFactory _scopeFactory;
	private readonly ILogger<PipelineRunWorker> _logger;

	public PipelineRunWorker(
		IServiceScopeFactory scopeFactory,
		ILogger<PipelineRunWorker> logger)
	{
		_scopeFactory = scopeFactory;
		_logger = logger;
	}

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		while (!stoppingToken.IsCancellationRequested)
		{
			try
			{
				var pipelineRunId = await FindNextPipelineRunAsync(stoppingToken);
				if (pipelineRunId is null)
				{
					await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
					continue;
				}

				await using var scope = _scopeFactory.CreateAsyncScope();
				var pipelineRunService = scope.ServiceProvider
					.GetRequiredService<IPipelineRunService>();
				await pipelineRunService.ProcessPipelineRunAsync(
					pipelineRunId.Value,
					stoppingToken);
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				break;
			}
			catch (Exception exception)
			{
				_logger.LogError(exception, "Pipeline run failed");
				await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
			}
		}
	}

	private async Task<Guid?> FindNextPipelineRunAsync(CancellationToken cancellationToken)
	{
		await using var scope = _scopeFactory.CreateAsyncScope();
		var db = scope.ServiceProvider.GetRequiredService<GenomixDbContext>();

		return await db.PipelineRuns
			.AsNoTracking()
			.Where(run =>
				run.Status == PipelineRunStatus.QUEUED
				|| run.Status == PipelineRunStatus.RUNNING)
			.OrderBy(run => run.CreatedAt)
			.Select(run => (Guid?)run.PipelineRunID)
			.FirstOrDefaultAsync(cancellationToken);
	}
}
