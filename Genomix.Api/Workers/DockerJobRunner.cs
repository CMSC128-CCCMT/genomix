using Docker.DotNet;
using Docker.DotNet.Models;
using Genomix.Api.Services;
using Genomix.Core.Entities;
using System.Text.RegularExpressions;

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
	private readonly IStorageService _storage;

	public DockerJobRunner(ILogger<DockerJobRunner> logger, IStorageService storage)
	{
		_logger = logger;
		_storage = storage;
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
		var workspace = _storage.CreateJobWorkspace(job.JobID);
		var hostOutDir = Path.Combine(workspace, "output");
		var inputBinds = new List<string>();
		var command = job.CommandBody;

		foreach (var input in job.Inputs)
		{
			if (input.File is null)
			{
				throw new InvalidOperationException(
					$"Input file {input.FileID} was not loaded for job {job.JobID}.");
			}

			if (!IsValidPortName(input.InputName))
			{
				throw new InvalidOperationException(
					$"Job input name '{input.InputName}' is not a valid port name.");
			}

			if (!File.Exists(input.File.ServerPath))
			{
				throw new FileNotFoundException(
					$"Input file '{input.File.OriginalFileName}' is missing from storage.",
					input.File.ServerPath);
			}

			var fileName = Path.GetFileName(input.File.OriginalFileName);
			var extensionStart = fileName.IndexOf('.');
			var extensionSuffix = extensionStart >= 0 ? fileName[extensionStart..] : string.Empty;
			var containerPath = $"/data/{input.InputName}{extensionSuffix}";
			inputBinds.Add($"{input.File.ServerPath}:{containerPath}:ro");
			command = command.Replace(
				$"[[{input.InputName}]]",
				QuoteShellArgument(containerPath),
				StringComparison.Ordinal);
		}

		if (Regex.IsMatch(command, @"\[\[[^\]]+\]\]"))
		{
			throw new InvalidOperationException(
				$"Job command contains an input placeholder with no matching file input.");
		}

		string[] fullCommandArray = ["sh", "-c", command];

		var container = await dockerClient.Containers.CreateContainerAsync(
			new CreateContainerParameters
			{
				Image = imageReference,
				Cmd = fullCommandArray,
				AttachStdout = true,
				AttachStderr = true,
				Tty = false,
				WorkingDir = "/out",
				Name = $"genomix-job-{job.JobID:N}",
				HostConfig = new HostConfig
				{
					Binds = [.. inputBinds, $"{hostOutDir}:/out"]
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

		/*
		note: we dont actually return any value from the Docker script, only
		returning the container's status code to indicate if the job worked or not

		we entirely expect our containers to output their files separately
		*/
		return new JobRunResult(
			container.ID,
			checked((int)waitResponse.StatusCode),
			hostOutDir);


	}

	private static bool IsValidPortName(string portName) =>
		!string.IsNullOrWhiteSpace(portName)
		&& portName.Length <= 100
		&& char.IsAsciiLetterOrDigit(portName[0])
		&& portName.All(character =>
			char.IsAsciiLetterOrDigit(character) || character is '_' or '-');

	private static string QuoteShellArgument(string argument) =>
		$"'{argument.Replace("'", "'\\''", StringComparison.Ordinal)}'";
}