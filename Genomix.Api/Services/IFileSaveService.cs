using Genomix.Core.Entities;

namespace Genomix.Api.Services;

public interface IFileSaveService
{
	Task<UploadSession> StartFileSaveAsync(
		Guid uploaderId,
		string fileName,
		long fileSize,
		CancellationToken cancellationToken);

	Task SaveChunkAsync(
		Guid uploadId,
		Guid uploaderId,
		int index,
		Stream content,
		long contentLength,
		CancellationToken cancellationToken);

	Task<IReadOnlyList<int>> GetMissingChunksAsync(
		Guid uploadId,
		Guid uploaderId,
		CancellationToken cancellationToken);

	Task<FileRecord> CompleteUploadAsync(
		Guid uploadId,
		Guid uploaderId,
		CancellationToken cancellationToken);
}
