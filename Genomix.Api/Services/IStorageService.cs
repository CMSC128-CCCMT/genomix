using Genomix.Core.Entities;

namespace Genomix.Api.Services;

public interface IStorageService
{
	void CreateSessionDirectory(Guid uploadId);

	Task SaveChunkAsync(
		UploadSession session,
		int index,
		Stream content,
		long contentLength,
		CancellationToken cancellationToken
	);

	IReadOnlyList<int> FindMissingChunks(UploadSession session);

	Task<StoredUploadFile> AssembleFileAsync(
		UploadSession session,
		Guid fileId,
		CancellationToken cancellationToken
	);

	string CreateJobWorkspace(Guid jobId);

	Task<StoredUploadFile> StoreJobOutputFileAsync(
		string sourcePath,
		Guid fileId,
		CancellationToken cancellationToken
	);

	void DeleteJobWorkspace(Guid jobId);

	void DeleteCompletedFile(Guid fileId);

	void DeleteSessionDirectory(Guid uploadId);
}

public sealed record StoredUploadFile(string Path, int Checksum);
