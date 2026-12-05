using Genomix.Core.Entities;

namespace Genomix.Api.Workers;

// Class: IJobRunner.cs {white}
/*
Lightweight interface defining common behavior between all 
JobRunners, allowing us to create FakeJobRunners.

JobRunners and JobWorkers are not the same! JobWorkers only
find a job to work on and rely on a JobRunner to actually
do the Job
*/


public interface IJobRunner
{
    Task<JobRunResult> RunAsync(
        Job job,
        CancellationToken cancellationToken
	);
}