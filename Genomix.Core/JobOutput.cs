namespace Genomix.Core.Entities;

public class JobOutput
{
	// primary and foreign keys
	public Guid JobOutputID { get; set; }
	public Guid JobID { get; set; }
	public Guid FileID { get; set; }

	// properties
	public string OutputName { get; set; }
	public Job Job { get; set; } = null!;
	public FileRecord File { get; set; } = null!;


	public JobOutput(
		Guid jobOutputID,
		Guid jobID,
		Guid fileID,
		string outputName
	)
	{
		JobOutputID = jobOutputID;
		JobID = jobID;
		FileID = fileID;
		OutputName = outputName;
	}
}
