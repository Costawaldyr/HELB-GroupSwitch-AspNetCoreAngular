using GroupSwitch.Business.Assignments.Exceptions;
using GroupSwitch.Data.Entities;

namespace GroupSwitch.Business.Assignments.Rules
{
	public static class AssignmentRules
	{
		public static void EnsureGroupBelongsToBlock(StudentGroup studentGroup, int studyBlockId)
		{
			if (studentGroup.StudyBlockId != studyBlockId)
			{
				throw new GroupNotInBlockException(studentGroup.Id, studyBlockId);
			}
		}

		public static void EnsureGroupHasRoom(StudentGroup studentGroup)
		{
			if (studentGroup.Capacity is int capacity && studentGroup.Assignments.Count >= capacity)
			{
				throw new GroupFullException(studentGroup.Id, capacity);
			}
		}
	}
}