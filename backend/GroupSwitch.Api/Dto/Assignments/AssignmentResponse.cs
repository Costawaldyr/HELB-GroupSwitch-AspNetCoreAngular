using GroupSwitch.Data.Entities;

namespace GroupSwitch.Api.Dto.Assignments
{
	public record AssignmentResponse(int StudyBlockId, string StudyBlockName, int StudentGroupId, string StudentGroupName)
	{
		public static AssignmentResponse FromEntity(Assignment assignment)
		{
			StudyBlock studyBlock = NavigationGuard.Loaded(assignment.StudyBlock, nameof(Assignment.StudyBlock));
			StudentGroup studentGroup = NavigationGuard.Loaded(assignment.StudentGroup, nameof(Assignment.StudentGroup));

			return new AssignmentResponse(studyBlock.Id, studyBlock.Name, studentGroup.Id, studentGroup.Name);
		}
	}
}