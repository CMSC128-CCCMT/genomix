using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Genomix.Core.Entities;
using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Api.Workers;

// Class: JobWorker.cs {white}
/*
A class that inherits BackgroundService; essentially executes
a Job in the background of the program.

*/


public sealed class JobWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IJobRunner _runner;
    private readonly ILogger<JobWorker> _logger;

    public JobWorker(
        IServiceScopeFactory scopeFactory,
        IJobRunner runner,
        ILogger<JobWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _runner = runner;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Job worker started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var foundJob = await TryProcessNextJobAsync(stoppingToken);

                if (!foundJob)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Error while processing queued jobs");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task<bool> TryProcessNextJobAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GenomixDbContext>();

        var job = await db.Jobs
            .Include(candidate => candidate.Tool)
            .Include(candidate => candidate.Inputs)
                .ThenInclude(input => input.File)
            .Where(candidate => candidate.Status == JobStatus.QUEUED)
            .OrderBy(candidate => candidate.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (job is null)
        {
            return false;
        }

        job.Status = JobStatus.RUNNING;
        job.StartedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            var result = await _runner.RunAsync(job, cancellationToken);

            job.ContainerID = result.ContainerId;
            job.ExitCode = result.ExitCode;
            job.FinishedAt = DateTime.UtcNow;
            job.Status = result.ExitCode == 0
                ? JobStatus.FINISHED
                : JobStatus.FAILED;

            var outputDirectory = Path.GetFullPath(Path.Combine("jobs", job.JobID.ToString()));
            foreach (var path in Directory.Exists(outputDirectory)
                ? Directory.GetFiles(outputDirectory)
                : [])
            {
                var outputName = Path.GetFileName(path);
                var fileId = Guid.NewGuid();
                db.Files.Add(new FileRecord(
                    fileId,
                    job.JobID,
                    null,
                    outputName,
                    path,
                    DateTime.UtcNow,
                    Path.GetExtension(outputName),
                    new FileInfo(path).Length,
                    0));
                db.JobOutput.Add(new JobOutput(Guid.NewGuid(), job.JobID, fileId, outputName));
            }

            if (job.Status == JobStatus.FAILED)
            {
                job.ErrorMessage = $"Runner exited with code {result.ExitCode}.";
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            job.Status = JobStatus.FAILED;
            job.FinishedAt = DateTime.UtcNow;
            job.ErrorMessage = exception.Message;

            _logger.LogError(exception, "Job {JobId} failed", job.JobID);
        }

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}

// !!old implementation!!
// public class JobWorker : BackgroundService
// {
// 	private readonly ILogger<JobWorker> _logger;

//     public JobWorker(ILogger<JobWorker> logger)
//     {
//         _logger = logger;
//     }

// 	private async FindOldestJob()
// 	{
// 		await using var scope = _scopeFactory.CreateAsyncScope();
// 		var db = scope.ServiceProvider.GetRequiredService<GenomixDbContext>();
// 	}

// 	// this override defines the thing the object will be doing
// 	// in the background: which is process jobs
//     protected override async Task ExecuteAsync(CancellationToken stoppingToken)
//     {
//         _logger.LogInformation("JobWorker started");

// 		// CancellationToken is monitored and is used as the stopper
//         while (!stoppingToken.IsCancellationRequested)
//         {
//             try
//             {
//                 await FindOldestJob();
//                 _logger.LogInformation("Doing work at {time}", DateTimeOffset.Now);

//                 await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
//             }
//             catch (OperationCanceledException)
//             {
//                 // app is shutting down, exit quietly
//             }
//             catch (Exception ex)
//             {
//                 _logger.LogError(ex, "Error in JobWorker");
//             }
//         }
//     }
// }
