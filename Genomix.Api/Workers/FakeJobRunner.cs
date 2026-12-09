using Genomix.Core.Entities;

namespace Genomix.Api.Workers;

// Class: FakeJobRunner.cs {white}
/*
This runner does not start a container. It just mimics a 
successful run. Later should be replaced with a Docker 
implementation that uses the job’s tool image.
*/


public sealed record JobRunResult(
	string ContainerId,
	int ExitCode,
	string? OutputDirectory = null);

public sealed class FakeJobRunner : IJobRunner
{
    public async Task<JobRunResult> RunAsync(
        Job job,
        CancellationToken cancellationToken)
    {
        // just wait 2 seconds and then mark as finished
        await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        return new JobRunResult("fake-container-" + job.JobID, 0);
    }
}