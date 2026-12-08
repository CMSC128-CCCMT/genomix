using Docker.DotNet;
using Docker.DotNet.Models;
using Genomix.Core.Entities;

namespace Genomix.Api.Workers;

// Class: DockerJobRunner.cs {white}
/*
This runner actually does start a container. Its RunAsync()
is called when it is made to run, and that leads to an
actual Docker container being started and run.
*/


public sealed class DockerJobRunner : IJobRunner
{
	private readonly ILogger<DockerJobRunner> _logger;

	public DockerJobRunner(ILogger<DockerJobRunner> logger)
	{
		_logger = logger;
	}


	/*
	This is the async method that serves as the main entry
	point to running a Docker Job (passed in as an arg)
	*/
	public async Task<JobRunResult> RunAsync(
		Job job,
		CancellationToken cancellationToken)
	{
		// --->> Validate and initialize Docker client {r}
		/*
		first, we take the image ref from the tool object, 
		which it does store in DB; throw exception if the
		tool ID doesnt actually have an image ref (rip bozo)
		*/
		var imageReference = job.Tool.ImageReference;
		if (string.IsNullOrWhiteSpace(imageReference))
		{
			throw new InvalidOperationException(
				$"Tool {job.ToolID} does not have a Docker image reference."
			);
		}

		/*
		we create a new Docker client to use and manipulate
		for our nefarious purposes...
		*/
		using var dockerClient = new DockerClientBuilder().Build();

		/*
		log log log!!
		*/
		_logger.LogInformation(
			"Pulling Docker image {ImageReference} for job {JobId}",
			imageReference,
			job.JobID
		);
		

		// --->> pull the Docker image {o}
		/*
		images are static blueprints; containers are live instances
		of those images

		CreateImageAsync is bad naming; it actually just pulls an
		image from a registry via a Docker API endpoint and doesnt
		"create" a new image in the same way it "creates" a container

		also note: since this is essentially "pulling", it should
		only be done once buttt for now its fine if it pulls every 
		time (work in progress) (probably)
		*/
		await dockerClient.Images.CreateImageAsync(
			new ImagesCreateParameters { FromImage = imageReference },
			authConfig: null,
			progress: new Progress<JSONMessage>(_ => { }),
			cancellationToken
		);
		

		// --->> Build the actual container {y}
		/*
		asynchronously create a container using the image as the
		blueprint as intended
		*/
		string[] fullCommandArray = job.Inputs.Count > 0
			? ["fastqc", "--outdir", "/out", "/data/input"]
			: ["sh", "-c", job.CommandBody];

		var hostInputDir = @"C:\dev\Genomix\TestData"; 
		var hostOutDir   = Path.GetFullPath(Path.Combine("jobs", job.JobID.ToString()));
		Directory.CreateDirectory(hostOutDir);

		var container = await dockerClient.Containers.CreateContainerAsync(
			new CreateContainerParameters
			{
				Image = imageReference,
				Cmd = fullCommandArray,
				AttachStdout = true,
				AttachStderr = true,
				Tty = false,
				Name = $"genomix-job-{job.JobID:N}",
				HostConfig = new HostConfig
				{
					Mounts = job.Inputs.Count > 0
						? new List<Mount>
						{
							new() { Type = "bind", Source = job.Inputs.First().File.ServerPath, Target = "/data/input", ReadOnly = true },
							new() { Type = "bind", Source = hostOutDir, Target = "/out" }
						}
						: new List<Mount>
						{
							new() { Type = "bind", Source = hostInputDir, Target = "/data" },
							new() { Type = "bind", Source = hostOutDir, Target = "/out" }
						}
				}
			},
			cancellationToken
		);

		/*
		throw exception if were unable to make a new container
		*/
		if (string.IsNullOrWhiteSpace(container.ID))
		{
			throw new InvalidOperationException(
				$"Docker did not return a container ID for job {job.JobID}.");
		}

		Directory.CreateDirectory(hostOutDir);


		// Start the container {g}
		/*
		try to start the container, again asynchronously, and
		started = true if the container starts successfully
		*/
		var started = await dockerClient.Containers.StartContainerAsync(
			container.ID,
			new ContainerStartParameters(),
			cancellationToken
		);

		/*
		throw exception if were unable to start the container
		*/
		if (!started)
		{
			throw new InvalidOperationException(
				$"Docker could not start container {container.ID} for job {job.JobID}."
			);
		}


		// Wait for the container to finish and get output {b}
		/*
		save the response of the Docker client's container once it
		finishes processing
		*/
		var waitResponse = await dockerClient.Containers.WaitContainerAsync(
			container.ID,
			cancellationToken
		);

		/*
		log log log
		*/
		_logger.LogInformation(
			"Docker container {ContainerId} for job {JobId} exited with code {ExitCode}",
			container.ID,
			job.JobID,
			waitResponse.StatusCode
		);

		try
		{
			var logLines = new List<string>();
			await dockerClient.Containers.GetContainerLogsAsync(
				container.ID,
				new ContainerLogsParameters { ShowStdout = true, ShowStderr = true },
				new InlineProgress<string>(logLines.Add),
				cancellationToken);
			await File.WriteAllLinesAsync(Path.Combine(hostOutDir, "run.log"), logLines, cancellationToken);
		}
		catch (Exception exception) when (exception is not OperationCanceledException)
		{
			_logger.LogWarning(exception, "Could not save logs for job {JobId}", job.JobID);
		}

		/*
		note: we dont actually return any value from the Docker script, only
		returning the container's status code to indicate if the job worked or not

		we entirely expect our containers to output their files separately
		*/
		return new JobRunResult(container.ID, checked((int)waitResponse.StatusCode));


	}

	private sealed class InlineProgress<T>(Action<T> report) : IProgress<T>
	{
		public void Report(T value) => report(value);
	}
}
