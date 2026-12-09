using Genomix.Core.Entities;

namespace Genomix.Api.Services;

// Singleton Service: LocalStorageService {white}
/*
Writes upload chunks and completed files to local disk. FileSaveService
orchestrates this storage and handles upload-session checks and database
updates; this service validates chunk indexes and lengths.

This service handles the creation of session directories, saving 
of file chunks, finding missing chunks, and assembling the final 
file from the uploaded chunks.
*/


public sealed class LocalStorageService : IStorageService
{
	private const int BufferSize = 1024 * 1024;
	private const string StorageRootDir = "";

	// CRC32 table for checksum calculation
	private static readonly uint[] Crc32Table = CreateCrc32Table();

	// where temporary chunks are stored before assembly
	private readonly string _stagingDirectory;

	// where the final assembled files are stored
	private readonly string _filesDirectory;
	private readonly string _jobsDirectory;


	// Constructor: LocalStorageService {r}
	public LocalStorageService(
		IWebHostEnvironment environment,
		IConfiguration configuration)
	{
		var configuredRoot = configuration["FileStorage:RootDirectory"];
		var root = StorageRootDir;
		
		if (root == "")
		{
			root = string.IsNullOrWhiteSpace(configuredRoot)
				? Path.Combine(environment.ContentRootPath, "App_Data", "uploads")
				: Path.IsPathRooted(configuredRoot)
					? configuredRoot
					: Path.Combine(environment.ContentRootPath, configuredRoot);
		}

		var fullRoot = Path.GetFullPath(root);
		_stagingDirectory = Path.Combine(fullRoot, ".staging");
		_filesDirectory = Path.Combine(fullRoot, "files");
		_jobsDirectory = Path.Combine(fullRoot, "jobs");

		// create the directories if they don't exist
		Directory.CreateDirectory(_stagingDirectory);
		Directory.CreateDirectory(_filesDirectory);
	}
		

	// SaveChunkAsync() {o}
	/*
	Validates the chunk index and expected byte length, streams the chunk
	to a temporary file using a fixed-size buffer, then moves it into its
	numbered staging path. Retrying a chunk replaces that chunk.
	*/
	public async Task SaveChunkAsync(
		UploadSession session,
		int index,
		Stream content,
		long contentLength,
		CancellationToken cancellationToken)
	{
		if (index < 0 || index >= session.ChunkCount)
		{
			throw new ArgumentOutOfRangeException(nameof(index), "Chunk index is outside the upload.");
		}

		var expectedLength = GetExpectedChunkLength(session, index);
		if (contentLength != expectedLength)
		{
			throw new InvalidDataException(
				$"Chunk {index} must contain exactly {expectedLength} bytes.");
		}

		var chunkPath = GetChunkPath(session.UploadID, index);
		var temporaryPath = $"{chunkPath}.{Guid.NewGuid():N}.tmp";

		try
		{
			await using (var output = new FileStream(
				temporaryPath,
				FileMode.CreateNew,
				FileAccess.Write,
				FileShare.None,
				BufferSize,
				FileOptions.Asynchronous | FileOptions.SequentialScan))
			{
				await CopyExactlyAsync(content, output, expectedLength, cancellationToken);
				await output.FlushAsync(cancellationToken);
			}

			File.Move(temporaryPath, chunkPath, overwrite: true);
		}
		finally
		{
			if (File.Exists(temporaryPath))
			{
				File.Delete(temporaryPath);
			}
		}
	}


	// FindMissingChunks() {g}
	/*
	Returns chunk indexes whose staging files are absent or have a size
	that does not match the session's expected size for that chunk.
	*/
	public IReadOnlyList<int> FindMissingChunks(UploadSession session)
	{
		var missing = new List<int>();
		for (var index = 0; index < session.ChunkCount; index++)
		{
			var path = GetChunkPath(session.UploadID, index);
			var expectedLength = GetExpectedChunkLength(session, index);
			if (!File.Exists(path) || new FileInfo(path).Length != expectedLength)
			{
				missing.Add(index);
			}
		}

		return missing;
	}


	// AssembleFileAsync() {b}
	/*
	Combines the staged chunks in index order into a temporary file,
	calculates its CRC-32 checksum, and moves the completed file into the
	permanent files directory. Returns the final path and checksum.
	*/
	public async Task<StoredUploadFile> AssembleFileAsync(
		UploadSession session,
		Guid fileId,
		CancellationToken cancellationToken)
	{
		var finalPath = Path.Combine(_filesDirectory, fileId.ToString("N"));
		var temporaryPath = $"{finalPath}.{Guid.NewGuid():N}.tmp";

		try
		{
			var checksum = await AssembleChunksAsync(session, temporaryPath, cancellationToken);
			File.Move(temporaryPath, finalPath);
			return new StoredUploadFile(finalPath, checksum);
		}
		finally
		{
			if (File.Exists(temporaryPath))
			{
				File.Delete(temporaryPath);
			}
		}
	}


	// AssembleChunksAsync() {i}
	/*
	Reads each staged chunk sequentially, verifies its expected length,
	writes it to the output stream, and updates the CRC-32 checksum.
	Finally verifies that the assembled byte count matches the session.
	*/
	private async Task<int> AssembleChunksAsync(
		UploadSession session,
		string outputPath,
		CancellationToken cancellationToken)
	{
		var buffer = new byte[BufferSize];
		var totalBytes = 0L;
		var crc = uint.MaxValue;

		await using var output = new FileStream(
			outputPath,
			FileMode.CreateNew,
			FileAccess.Write,
			FileShare.None,
			BufferSize,
			FileOptions.Asynchronous | FileOptions.SequentialScan);

		for (var index = 0; index < session.ChunkCount; index++)
		{
			var expectedLength = GetExpectedChunkLength(session, index);
			await using var input = new FileStream(
				GetChunkPath(session.UploadID, index),
				FileMode.Open,
				FileAccess.Read,
				FileShare.Read,
				BufferSize,
				FileOptions.Asynchronous | FileOptions.SequentialScan);

			if (input.Length != expectedLength)
			{
				throw new InvalidDataException($"Chunk {index} has an unexpected size.");
			}

			long chunkBytes = 0;
			int bytesRead;
			while ((bytesRead = await input.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
			{
				await output.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
				UpdateCrc32(ref crc, buffer, bytesRead);
				chunkBytes += bytesRead;
				totalBytes += bytesRead;
			}

			if (chunkBytes != expectedLength)
			{
				throw new InvalidDataException($"Chunk {index} was truncated during assembly.");
			}
		}

		if (totalBytes != session.FileSize)
		{
			throw new InvalidDataException("Assembled file size does not match the upload.");
		}

		await output.FlushAsync(cancellationToken);
		return unchecked((int)~crc);
	}


	// CopyExactlyAsync() {v}
	/*
	Copies exactly the expected number of bytes from the input stream.
	Throws InvalidDataException if the stream ends early or contains
	extra data.
	*/
	private static async Task CopyExactlyAsync(
		Stream input,
		Stream output,
		long expectedLength,
		CancellationToken cancellationToken)
	{
		var buffer = new byte[BufferSize];
		var remaining = expectedLength;

		/*
		read from input stream, write to output stream, keeping track
		of the expected length
		*/
		while (remaining > 0)
		{
			var bytesToRead = (int)Math.Min(buffer.Length, remaining);
			var bytesRead = await input.ReadAsync(buffer.AsMemory(0, bytesToRead), cancellationToken);
			if (bytesRead == 0)
			{
				throw new InvalidDataException("Chunk ended before its expected length.");
			}

			await output.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
			remaining -= bytesRead;
		}

		if (await input.ReadAsync(buffer.AsMemory(0, 1), cancellationToken) != 0)
		{
			throw new InvalidDataException("Chunk exceeds its expected length.");
		}
	}


	// (Storage Operations) {white}
	/*
	Filesystem operations exposed to FileSaveService through IStorageService.
	*/
	public void DeleteCompletedFile(Guid fileId)
	{
		/*
		Deletes the final assembled file from the local storage. Typically 
		called if saving the file record to the database fails, to avoid 
		orphaned files.
		*/
		File.Delete(Path.Combine(_filesDirectory, fileId.ToString("N")));
	}

	public string CreateJobWorkspace(Guid jobId)
	{
		var workspace = Path.Combine(_jobsDirectory, jobId.ToString("N"));
		Directory.CreateDirectory(Path.Combine(workspace, "output"));
		return workspace;
	}

	public async Task<StoredUploadFile> StoreJobOutputFileAsync(
		string sourcePath,
		Guid fileId,
		CancellationToken cancellationToken)
	{
		var finalPath = Path.Combine(_filesDirectory, fileId.ToString("N"));
		var temporaryPath = $"{finalPath}.{Guid.NewGuid():N}.tmp";
		var buffer = new byte[BufferSize];
		var crc = uint.MaxValue;

		try
		{
			await using (var input = new FileStream(
				sourcePath,
				FileMode.Open,
				FileAccess.Read,
				FileShare.Read,
				BufferSize,
				FileOptions.Asynchronous | FileOptions.SequentialScan))
			await using (var output = new FileStream(
				temporaryPath,
				FileMode.CreateNew,
				FileAccess.Write,
				FileShare.None,
				BufferSize,
				FileOptions.Asynchronous | FileOptions.SequentialScan))
			{
				int bytesRead;
				while ((bytesRead = await input.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
				{
					await output.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
					UpdateCrc32(ref crc, buffer, bytesRead);
				}

				await output.FlushAsync(cancellationToken);
			}

			File.Move(temporaryPath, finalPath);
			return new StoredUploadFile(finalPath, unchecked((int)~crc));
		}
		finally
		{
			if (File.Exists(temporaryPath))
			{
				File.Delete(temporaryPath);
			}
		}
	}

	public void DeleteJobWorkspace(Guid jobId)
	{
		var workspace = Path.Combine(_jobsDirectory, jobId.ToString("N"));
		if (Directory.Exists(workspace))
		{
			Directory.Delete(workspace, recursive: true);
		}
	}

	public void CreateSessionDirectory(Guid uploadId)
	{
		/*
		Creates a new directory for the upload session, where the individual 
		file chunks will be stored temporarily. The directory is named after 
		the upload ID.
		*/
		Directory.CreateDirectory(GetSessionDirectory(uploadId));
	}

	public void DeleteSessionDirectory(Guid uploadId)
	{
		/*
		Removes all staged chunks for the specified upload session after
		the completed file has been recorded.
		*/
		Directory.Delete(GetSessionDirectory(uploadId), recursive: true);	
	}


	// (Private Helper Methods) {white}
	/*
	Helper methods, but private B) Used throughout the impl of
	this service.
	*/
	private string GetSessionDirectory(Guid uploadId)
	{
		return Path.Combine(_stagingDirectory, uploadId.ToString("N"));
	}

	private string GetChunkPath(Guid uploadId, int index)
	{
		return Path.Combine(GetSessionDirectory(uploadId), $"{index:D8}.part");
	}

	private static long GetExpectedChunkLength(UploadSession session, int index)
	{
		var offset = (long)index * session.ChunkSize;
		return Math.Min(session.ChunkSize, session.FileSize - offset);
	}


	// Checksum methods {white}
	/*
	Helpers for calculating the CRC-32 value stored in FileRecord.Checksum.
	The value can support later checks for accidental corruption, but this
	code does not compare it with a client-provided checksum. CRC-32 is not
	a cryptographic hash.
	*/
	private static void UpdateCrc32(ref uint crc, byte[] buffer, int count)
	{
		// Update the running CRC-32 value with the bytes just read.
		for (var index = 0; index < count; index++)
		{
			crc = Crc32Table[(crc ^ buffer[index]) & 0xFF] ^ (crc >> 8);
		}
	}

	private static uint[] CreateCrc32Table()
	{
		// Precompute the standard CRC-32 lookup table once for reuse.
		var table = new uint[256];
		for (uint index = 0; index < table.Length; index++)
		{
			var value = index;
			for (var bit = 0; bit < 8; bit++)
			{
				value = (value & 1) == 1
					? 0xEDB88320u ^ (value >> 1)
					: value >> 1;
			}

			table[index] = value;
		}

		return table;
	}


}
