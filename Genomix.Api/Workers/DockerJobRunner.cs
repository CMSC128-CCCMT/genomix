using Docker.DotNet;
using Docker.DotNet.Models;
using Genomix.Core.Entities;

namespace Genomix.Api.Workers;

public sealed class DockerJobRunner : IJobRunner
{
    private readonly ILogger<DockerJobRunner> _logger;

    public DockerJobRunner(ILogger<DockerJobRunner> logger)
    {
        _logger = logger;
    }

    public async Task<JobRunResult> RunAsync(
        Job job,
        CancellationToken cancellationToken)
    {
        var imageReference = job.Tool.ImageReference;
        if (string.IsNullOrWhiteSpace(imageReference))
        {
            throw new InvalidOperationException(
                $"Tool {job.ToolID} does not have a Docker image reference.");
        }

        using var dockerClient = new DockerClientBuilder().Build();

        _logger.LogInformation(
            "Pulling Docker image {ImageReference} for job {JobId}",
            imageReference,
            job.JobID);

        await dockerClient.Images.CreateImageAsync(
            new ImagesCreateParameters { FromImage = imageReference },
            authConfig: null,
            progress: new Progress<JSONMessage>(_ => { }),
            cancellationToken);

        var container = await dockerClient.Containers.CreateContainerAsync(
            new CreateContainerParameters
            {
                Image = imageReference,
                Cmd = ["sh", "-c", "echo hello from container"],
                AttachStdout = true,
                AttachStderr = true,
                Tty = false,
                HostConfig = new HostConfig
                {
                    AutoRemove = false
                },
                Name = $"genomix-job-{job.JobID:N}"
            },
            cancellationToken);

        if (string.IsNullOrWhiteSpace(container.ID))
        {
            throw new InvalidOperationException(
                $"Docker did not return a container ID for job {job.JobID}.");
        }

        var started = await dockerClient.Containers.StartContainerAsync(
            container.ID,
            new ContainerStartParameters(),
            cancellationToken);

        if (!started)
        {
            throw new InvalidOperationException(
                $"Docker could not start container {container.ID} for job {job.JobID}.");
        }

        var waitResponse = await dockerClient.Containers.WaitContainerAsync(
            container.ID,
            cancellationToken);

        _logger.LogInformation(
            "Docker container {ContainerId} for job {JobId} exited with code {ExitCode}",
            container.ID,
            job.JobID,
            waitResponse.StatusCode);

        return new JobRunResult(container.ID, checked((int)waitResponse.StatusCode));
    }
}