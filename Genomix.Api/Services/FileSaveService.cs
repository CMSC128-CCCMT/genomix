using Genomix.Core.Entities;
using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Api.Services;

// Scoped Service: FileSaveService {white}
/*
Orchestrates the process of saving a file, typically called upon when 
handling new file uploads.

Responsible for orchestration, validation, and database work, while
LocalStorageService is responsible for actually saving the file to
disk, including the chunkifying protocol.
*/


public sealed class FileSaveService : IFileSaveService
{
	// Chunks are 64 MiB; uploads are limited to 100 GiB.
	internal const int ChunkSizeBytes = 64 * 1024 * 1024;
	private const long MaxFileSizeBytes = 100L * 1024 * 1024 * 1024;

	// Handles filesystem operations separately from upload-session persistence.
	private readonly IStorageService _localStorageService;
	private readonly GenomixDbContext _db;
	private readonly ILogger<FileSaveService> _logger;

	public FileSaveService(
		GenomixDbContext db,
		IStorageService localStorageService,
		ILogger<FileSaveService> logger)
	{
		_db = db;
		_localStorageService = localStorageService;
		_logger = logger;
	}


	// Entry point: StartFileSaveAsync() {r}
	/*
	Serves as the entry point for starting a file upload session.
	Validates the uploader ID, file name, and file size, creates a
	new UploadSession entity, and saves it to the database.

	Also creates a session directory in the file store for storing
	the uploaded chunks.
	*/
	public async Task<UploadSession> StartFileSaveAsync(
		Guid uploaderId,
		string fileName,
		long fileSize,
		CancellationToken cancellationToken)
	{
		if (uploaderId == Guid.Empty)
		{
			throw new ArgumentException("Uploader ID is required.", nameof(uploaderId));
		}

		if (!await _db.UserAccounts.AnyAsync(
			user => user.UserID == uploaderId,
			cancellationToken))
		{
			throw new KeyNotFoundException($"Uploader {uploaderId} was not found.");
		}

		var safeFileName = ValidateFileName(fileName);
		if (fileSize <= 0 || fileSize > MaxFileSizeBytes)
		{
			throw new ArgumentOutOfRangeException(
				nameof(fileSize),
				$"File size must be between 1 byte and {MaxFileSizeBytes} bytes.");
		}

		var chunkCount = checked((int)(((fileSize - 1) / ChunkSizeBytes) + 1));
		var createdAt = DateTime.UtcNow;
		var session = new UploadSession(
			uploadID: Guid.NewGuid(),
			uploaderID: uploaderId,
			originalFileName: safeFileName,
			fileSize: fileSize,
			chunkSize: ChunkSizeBytes,
			chunkCount: chunkCount,
			createdAt: createdAt,
			expiredAt: createdAt.AddHours(24),
			status: Status.ACTIVE
		);

		_localStorageService.CreateSessionDirectory(session.UploadID);
		_db.UploadSessions.Add(session);
		await _db.SaveChangesAsync(cancellationToken);

		return session;
	}


	// SaveChunkAsync() {o}
	/*
	Loads and validates the active upload session, then delegates chunk
	index, length, and disk-write validation to the storage service.
	*/
	public async Task SaveChunkAsync(
		Guid uploadId,
		Guid uploaderId,
		int index,
		Stream content,
		long contentLength,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(content);

		var session = await GetActiveSessionAsync(uploadId, uploaderId, cancellationToken);
		await _localStorageService.SaveChunkAsync(
			session,
			index,
			content,
			contentLength,
			cancellationToken
		);
	}


	// GetMissingChunksAsync() {y}
	/*
	Returns the indexes of chunks that are absent or have an unexpected
	size for an active upload session.
	*/
	public async Task<IReadOnlyList<int>> GetMissingChunksAsync(
		Guid uploadId,
		Guid uploaderId,
		CancellationToken cancellationToken)
	{
		var session = await GetActiveSessionAsync(uploadId, uploaderId, cancellationToken);
		return _localStorageService.FindMissingChunks(session);
	}


	// CompleteUploadAsync() {g}
	/*
	Requires every chunk to be present, assembles the file through the
	storage service, and saves its FileRecord while marking the session
	complete. If saving the database changes fails, it attempts to remove
	the assembled file; staging cleanup failures are logged.
	*/
	public async Task<FileRecord> CompleteUploadAsync(
		Guid uploadId,
		Guid uploaderId,
		CancellationToken cancellationToken)
	{
		var session = await GetActiveSessionAsync(uploadId, uploaderId, cancellationToken);
		var missingChunks = _localStorageService.FindMissingChunks(session);
		if (missingChunks.Count > 0)
		{
			throw new InvalidOperationException(
				$"Upload is incomplete. Missing chunks: {string.Join(", ", missingChunks)}.");
		}

		var fileId = Guid.NewGuid();
		var storedFile = await _localStorageService.AssembleFileAsync(
			session,
			fileId,
			cancellationToken);

		var file = new FileRecord(
			fileID: fileId,
			producerID: null,
			uploaderID: session.UploaderID,
			originalFileName: session.OriginalFileName,
			serverPath: storedFile.Path,
			createdAt: DateTime.UtcNow,
			format: Path.GetExtension(session.OriginalFileName),
			size: session.FileSize,
			checksum: storedFile.Checksum);

		session.Status = Status.COMPLETED;
		_db.Files.Add(file);

		try
		{
			await _db.SaveChangesAsync(cancellationToken);
		}
		catch
		{
			try
			{
				_localStorageService.DeleteCompletedFile(fileId);
			}
			catch (IOException cleanupException)
			{
				_logger.LogError(
					cleanupException,
					"Could not remove assembled file {FilePath} after database save failed",
					storedFile.Path);
			}
			catch (UnauthorizedAccessException cleanupException)
			{
				_logger.LogError(
					cleanupException,
					"Could not remove assembled file {FilePath} after database save failed",
					storedFile.Path);
			}

			throw;
		}

		try
		{
			_localStorageService.DeleteSessionDirectory(uploadId);
		}
		catch (IOException cleanupException)
		{
			_logger.LogWarning(
				cleanupException,
				"Could not remove staging directory for completed upload {UploadId}",
				uploadId);
		}
		catch (UnauthorizedAccessException cleanupException)
		{
			_logger.LogWarning(
				cleanupException,
				"Could not remove staging directory for completed upload {UploadId}",
				uploadId);
		}

		return file;
	}


	// GetActiveSessionAsync() {b}
	/*
	Loads a session and verifies that it belongs to the supplied uploader,
	is still active, and has not passed its expiry time. Expired sessions
	are marked expired in the database before an error is returned.
	*/
	private async Task<UploadSession> GetActiveSessionAsync(
		Guid uploadId,
		Guid uploaderId,
		CancellationToken cancellationToken)
	{
		var session = await _db.UploadSessions.SingleOrDefaultAsync(
			upload => upload.UploadID == uploadId,
			cancellationToken);

		if (session is null)
		{
			throw new KeyNotFoundException($"Upload {uploadId} was not found.");
		}

		if (session.UploaderID != uploaderId)
		{
			throw new UploadOwnershipException("Upload belongs to a different user.");
		}

		if (session.Status != Status.ACTIVE)
		{
			throw new InvalidOperationException("Upload is no longer active.");
		}

		if (session.ExpiredAt <= DateTime.UtcNow)
		{
			session.Status = Status.EXPIRED;
			await _db.SaveChangesAsync(cancellationToken);
			throw new InvalidOperationException("Upload session has expired.");
		}

		return session;
	}


	// Utility method: ValidateFileName{i}
	/*
	Rejects blank names, names longer than 255 characters, control
	characters, and extensions longer than 50 characters. Removes any
	client-supplied directory components and returns only the file name.
	*/
	private static string ValidateFileName(string fileName)
	{
		if (string.IsNullOrWhiteSpace(fileName))
		{
			throw new ArgumentException("A valid file name is required.", nameof(fileName));
		}

		var safeFileName = Path.GetFileName(fileName.Replace('\\', '/'));
		if (string.IsNullOrWhiteSpace(safeFileName) ||
			safeFileName.Length > 255 ||
			safeFileName.Any(char.IsControl))
		{
			throw new ArgumentException("A valid file name is required.", nameof(fileName));
		}

		if (Path.GetExtension(safeFileName).Length > 50)
		{
			throw new ArgumentException(
				"File extension must be 50 characters or fewer.",
				nameof(fileName));
		}

		return safeFileName;
	}


}

public sealed class UploadOwnershipException(string message) : Exception(message)
{
	// empty class; a throwable exception
}
