using Genomix.Api.Endpoints;
using Genomix.Core.Entities;
using Genomix.Infrastructure;

namespace Genomix.Api.Services;

public sealed record FileChunk
{
	public required UploadSession SourceSession { get; init; }
	public required int Index { get; init; }
}


public class FileSaveService : IFileSaveService
{
	private GenomixDbContext _db;
	
	public FileSaveService(GenomixDbContext db)
	{
		_db = db;
	}

	public async Task<UploadSession> StartFileSaveAsync(
		Guid uploaderId,
		string fileName,
		long fileSize,
		CancellationToken cancellationToken)
	{
		var session = new UploadSession(
			uploadID: Guid.NewGuid(),
			uploaderID: uploaderId,
			originalFileName: fileName,
			fileSize: fileSize,
			chunkSize: 1024 * 1024, // 1 MB
			chunkCount: (int)Math.Ceiling((double)fileSize / (1024 * 1024)),
			createdAt: DateTime.UtcNow,
			expiredAt: DateTime.UtcNow.AddHours(1),
			status: Status.ACTIVE
		);

		_db.UploadSessions.Add(session);
		await _db.SaveChangesAsync(cancellationToken);

		return session;
	}


	public async Task SaveChunkAsync(
		Guid uploaderId, 
		int index,
		Stream content,
		long contentLength,
		CancellationToken cancellationToken)
	{
		// Implementation for saving a chunk of the file
	}


	public async Task<IReadOnlyList<int>> GetMissingChunks(
		Guid uploadId,
		CancellationToken cancellationToken)
	{
		// Implementation for retrieving missing chunks
		return new List<int>();
	}

	public Task<FileRecord> CompleteUploadAsync(
		Guid uploadId,
		CancellationToken cancellationToken)
	{
		throw new NotImplementedException();
	}
}