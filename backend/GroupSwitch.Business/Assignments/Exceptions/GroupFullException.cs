using System;

namespace GroupSwitch.Business.Assignments.Exceptions
{
	public class GroupFullException : Exception
	{
		public GroupFullException(int studentGroupId, int capacity)	: base($"Group {studentGroupId} has reached its capacity of {capacity}.")
		{
		}
	}
}