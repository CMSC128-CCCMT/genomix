namespace Genomix.Core.Entities;

public enum Status
{
	ACTIVE,
	EXPIRED,
	COMPLETED
}

public class UploadSession
{
	public Guid UploadID { get; set; }
	public Guid UploaderID { get; set; }
	public string OriginalFileName { get; set; }
	public long FileSize { get; set; }
	public int ChunkSize { get; set; }
	public int ChunkCount { get; set; }
	public DateTime CreatedAt { get; set; }
	public DateTime? ExpiredAt { get; set; }
	public Status Status { get; set; }

	public UploadSession(
		Guid uploadID, 
		Guid uploaderID,
		string originalFileName,
		long fileSize,
		int chunkSize,
		int chunkCount,
		DateTime createdAt,
		DateTime? expiredAt,
		Status status
	)
	{
		UploadID = uploadID;
		UploaderID = uploaderID;
		OriginalFileName = originalFileName;
		FileSize = fileSize;
		ChunkSize = chunkSize;
		ChunkCount = chunkCount;
		CreatedAt = createdAt;
		ExpiredAt = expiredAt;
		Status = status;
	}
}
