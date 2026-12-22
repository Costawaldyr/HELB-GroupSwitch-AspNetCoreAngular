namespace GroupSwitch.Business.Requests.Exceptions
{
	// The student's group changed after the request was sent, so the request no longer describes the persisted assignment.
	public class ChangeRequestOutdatedException : Exception
	{
		public ChangeRequestOutdatedException(int changeRequestId) : base($"Change request {changeRequestId} is outdated: the student's current group is no longer the one it was sent from.")
		{
		}
	}
}
