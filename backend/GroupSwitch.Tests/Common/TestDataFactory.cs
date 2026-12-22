using GroupSwitch.Data.Entities;
using System.Collections.Generic;

namespace GroupSwitch.Tests.Common
{
	public static class TestDataFactory
	{
		public const int DefaultStudyBlockId = 1;
		public const string DefaultStudyBlockName = "B1";
		public const string DefaultGroupName = "ES B1";

		public static StudyBlock CreateStudyBlock(int id, string name)
		{
			return new StudyBlock
			{
				Id = id,
				Name = name
			};
		}

		public static StudentGroup CreateStudentGroup(int id, int? capacity, int assignmentCount)
		{
			StudentGroup studentGroup = new StudentGroup
			{
				Id = id,
				Name = DefaultGroupName,
				Capacity = capacity,
				StudyBlockId = DefaultStudyBlockId
			};

			for (int index = 0; index < assignmentCount; index++)
			{
				studentGroup.Assignments.Add(CreateAssignment(index, id));
			}

			return studentGroup;
		}

		private static Assignment CreateAssignment(int index, int studentGroupId)
		{
			return new Assignment
			{
				Id = index,
				StudentId = index,
				StudentGroupId = studentGroupId,
				StudyBlockId = DefaultStudyBlockId
			};
		}
	}
}