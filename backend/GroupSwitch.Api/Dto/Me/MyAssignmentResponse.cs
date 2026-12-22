using GroupSwitch.Data.Entities;

namespace GroupSwitch.Api.Dto.Me
{
	public record MyAssignmentResponse(
		int AssignmentId,
		int StudyBlockId,
		string StudyBlockName,
		int GroupId,
		string GroupName,
		int? GroupCapacity
	)
	{
		public static MyAssignmentResponse FromEntity(Assignment assignment)
		{
			return new MyAssignmentResponse(
				assignment.Id,
				assignment.StudyBlockId,
				assignment.StudyBlock?.Name ?? string.Empty,
				assignment.StudentGroupId,
				assignment.StudentGroup?.Name ?? string.Empty,
				assignment.StudentGroup?.Capacity
			);
		}
	}
}
