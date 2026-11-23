namespace Genomix.Core.Entities;

public class UserAccount
{
	public Guid UserID { get; set; }
	public string Username { get; set; }
	public ICollection<Job> StartedJobs { get; set; } = new List<Job>();

	public UserAccount(Guid userID, string username)
	{
		UserID = userID;
		Username = username;
	}
}
