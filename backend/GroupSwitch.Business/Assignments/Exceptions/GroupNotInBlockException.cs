using System;

namespace GroupSwitch.Business.Assignments.Exceptions
{
	public class GroupNotInBlockException : Exception
	{
		public GroupNotInBlockException(int studentGroupId, int studyBlockId) : base($"Group {studentGroupId} does not belong to block {studyBlockId}.")
		{
		}
	}
}