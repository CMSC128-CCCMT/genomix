using Genomix.Api.Endpoints;
using Genomix.Core.Entities;
using Genomix.Infrastructure;

namespace Genomix.Api.Services;

public interface IFileSaveService
{
	public Task<UploadSession> StartFileSaveAsync(
		Guid uploaderId,
		string fileName,
		long fileSize,
		CancellationToken cancellationToken
	);

	public Task SaveChunkAsync(
		Guid uploaderId, 
		int index,
		Stream content,
		long contentLength,
		CancellationToken cancellationToken
	);

	public Task<IReadOnlyList<int>> GetMissingChunks(
		Guid uploadId,
		CancellationToken cancellationToken
	);
	
	public Task<FileRecord> CompleteUploadAsync(
		Guid uploadId,
		CancellationToken cancellationToken
	);
}