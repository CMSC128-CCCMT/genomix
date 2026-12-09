using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Genomix.Api.Services;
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
    private readonly IStorageService _storage;
    private readonly ILogger<JobWorker> _logger;

    public JobWorker(
        IServiceScopeFactory scopeFactory,
        IJobRunner runner,
        IStorageService storage,
        ILogger<JobWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _runner = runner;
        _storage = storage;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Job worker started");
        await MarkInterruptedJobsFailedAsync(stoppingToken);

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

        var storedFileIds = new List<Guid>();
        JobRunResult? result = null;
        try
        {
            result = await _runner.RunAsync(job, cancellationToken);

            job.ContainerID = result.ContainerId;
            job.ExitCode = result.ExitCode;
            job.FinishedAt = DateTime.UtcNow;
            job.Status = result.ExitCode == 0
                ? JobStatus.FINISHED
                : JobStatus.FAILED;

            if (job.Status == JobStatus.FAILED)
            {
                job.ErrorMessage = $"Runner exited with code {result.ExitCode}.";
            }

			if (job.Status == JobStatus.FINISHED && result.OutputDirectory is not null)
			{
				var outputFiles = Directory.EnumerateFiles(
					result.OutputDirectory,
					"*",
					SearchOption.TopDirectoryOnly).ToList();
				var outputNames = new HashSet<string>(StringComparer.Ordinal);

				foreach (var outputPath in outputFiles)
				{
					var outputName = GetOutputPortName(outputPath);
					if (!outputNames.Add(outputName))
					{
						throw new InvalidDataException(
							$"Job {job.JobID} produced more than one file for output port '{outputName}'.");
					}

					var outputPort = job.Tool?.OutputPorts.SingleOrDefault(port => port.Id == outputName);
					if (outputPort is null)
					{
						throw new InvalidDataException(
							$"Job {job.JobID} produced undeclared output port '{outputName}'.");
					}

					var format = GetOutputFormat(outputPath);
					if (!outputPort.AcceptsFormat(format))
					{
						throw new InvalidDataException(
							$"Output '{Path.GetFileName(outputPath)}' has format '{format}', which is not allowed for port '{outputName}'.");
					}

					var fileId = Guid.NewGuid();
					var storedFile = await _storage.StoreJobOutputFileAsync(
						outputPath,
						fileId,
						cancellationToken);
					storedFileIds.Add(fileId);

					var file = new FileRecord(
						fileID: fileId,
						producerID: job.JobID,
						uploaderID: job.RequesterID,
						originalFileName: Path.GetFileName(outputPath),
						serverPath: storedFile.Path,
						createdAt: DateTime.UtcNow,
						format: "." + format,
						size: new FileInfo(storedFile.Path).Length,
						checksum: storedFile.Checksum);

					db.Files.Add(file);
					db.JobOutputs.Add(new JobOutput(
						Guid.NewGuid(),
						job.JobID,
						fileId,
						outputName));
				}

				var missingOutputs = job.Tool!.OutputPorts
					.Where(port => !outputNames.Contains(port.Id))
					.Select(port => port.Id)
					.ToList();
				if (missingOutputs.Count > 0)
				{
					throw new InvalidDataException(
						$"Job {job.JobID} did not produce output port(s): {string.Join(", ", missingOutputs)}.");
				}
			}
			else if (job.Status == JobStatus.FINISHED && job.Tool?.OutputPorts.Count > 0)
			{
				throw new InvalidDataException(
					$"Job {job.JobID} did not provide an output directory for its declared outputs.");
			}

			await db.SaveChangesAsync(cancellationToken);

			if (result.OutputDirectory is not null)
			{
				DeleteJobWorkspace(job.JobID);
			}
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
			DeleteStoredFiles(storedFileIds);
			DeleteJobWorkspace(job.JobID);
            throw;
        }
        catch (Exception exception)
        {
			DeleteStoredFiles(storedFileIds);
			DeleteJobWorkspace(job.JobID);
			db.ChangeTracker.Clear();
			var failedJob = await db.Jobs.SingleAsync(
				candidate => candidate.JobID == job.JobID,
				cancellationToken);
			failedJob.Status = JobStatus.FAILED;
			failedJob.FinishedAt = DateTime.UtcNow;
			failedJob.ErrorMessage = exception.Message;
			await db.SaveChangesAsync(cancellationToken);

            _logger.LogError(exception, "Job {JobId} failed", job.JobID);
        }

        return true;
    }

	private async Task MarkInterruptedJobsFailedAsync(CancellationToken cancellationToken)
	{
		await using var scope = _scopeFactory.CreateAsyncScope();
		var db = scope.ServiceProvider.GetRequiredService<GenomixDbContext>();
		await db.Jobs
			.Where(job => job.Status == JobStatus.RUNNING)
			.ExecuteUpdateAsync(
				updates => updates
					.SetProperty(job => job.Status, JobStatus.FAILED)
					.SetProperty(job => job.FinishedAt, DateTime.UtcNow)
					.SetProperty(job => job.ErrorMessage, "The server restarted while this job was running."),
				cancellationToken);
	}

	private void DeleteStoredFiles(IEnumerable<Guid> fileIds)
	{
		foreach (var fileId in fileIds)
		{
			try
			{
				_storage.DeleteCompletedFile(fileId);
			}
			catch (IOException exception)
			{
				_logger.LogError(exception, "Could not remove output file {FileId} after job failure", fileId);
			}
			catch (UnauthorizedAccessException exception)
			{
				_logger.LogError(exception, "Could not remove output file {FileId} after job failure", fileId);
			}
		}
	}

	private void DeleteJobWorkspace(Guid jobId)
	{
		try
		{
			_storage.DeleteJobWorkspace(jobId);
		}
		catch (IOException exception)
		{
			_logger.LogWarning(exception, "Could not remove workspace for job {JobId}", jobId);
		}
		catch (UnauthorizedAccessException exception)
		{
			_logger.LogWarning(exception, "Could not remove workspace for job {JobId}", jobId);
		}
	}

	private static string GetOutputPortName(string outputPath)
	{
		var fileName = Path.GetFileName(outputPath);
		var separator = fileName.IndexOf('.');
		if (separator <= 0 || separator == fileName.Length - 1)
		{
			throw new InvalidDataException(
				$"Output '{fileName}' must be named <outputPortId>.<extension>.");
		}

		var outputName = fileName[..separator];
		if (!ToolPort.IsValidId(outputName))
		{
			throw new InvalidDataException(
				$"Output file '{fileName}' does not start with a valid output port ID.");
		}

		return outputName;
	}

	private static string GetOutputFormat(string outputPath)
	{
		var fileName = Path.GetFileName(outputPath);
		var separator = fileName.IndexOf('.');
		var format = separator >= 0
			? ToolPort.NormalizeFormat(fileName[(separator + 1)..])
			: null;

		if (format is null)
		{
			throw new InvalidDataException(
				$"Output '{fileName}' must have a valid extension after its port ID.");
		}

		return format;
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