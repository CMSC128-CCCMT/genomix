namespace Genomix.Core.Entities;


public class FileRecord
{
	// primary and foreign keys
	public Guid FileID { get; set; }
	public Guid? ProducerID { get; set; }
	public Guid? UploaderID { get; set; }

	// properties
	public string OriginalFileName { get; set; }
	public string ServerPath { get; set; }
	public DateTime CreatedAt { get; set; }
	public string Format { get; set; }
	public long Size { get; set; }
	public int Checksum { get; set; }

	public Job Producer { get; set; } = null!;
	public ICollection<JobInput> JobInputs { get; set; } = new List<JobInput>();
	public ICollection<JobOutput> JobOutputs { get; set; } = new List<JobOutput>();


	public FileRecord(	
		Guid fileID,
		Guid? producerID,
		Guid? uploaderID,
		string originalFileName,
		string serverPath,
		DateTime createdAt,
		string format,
		long size,
		int checksum
	)
	{
		FileID = fileID;
		ProducerID = producerID;
		UploaderID = uploaderID;

		OriginalFileName = originalFileName;
		ServerPath = serverPath;
		CreatedAt = createdAt;
		Format = format;
		Size = size;
		Checksum = checksum;
	}
}
