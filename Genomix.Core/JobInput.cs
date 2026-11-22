namespace Genomix.Core.Entities;

public class JobInput
{
	// primary and foreign keys
	public Guid JobInputID { get; set; }
	public Guid JobID { get; set; }
	public Guid FileID { get; set; }

	// properties
	public string InputName { get; set; }
	public Job Job { get; set; } = null!;
	public FileRecord File { get; set; } = null!;


	public JobInput(
		Guid jobInputID,
		Guid jobID,
		Guid fileID,
		string inputName
	)
	{
		JobInputID = jobInputID;
		JobID = jobID;
		FileID = fileID;
		InputName = inputName;
	}
}
