using GroupSwitch.Data.Entities;

namespace GroupSwitch.Api.Dto.student
{
	public record StudentGroupResponse(int Id, string Name, int? Capacity, int? StudyBlockId, int AssignedCount)
	{
		public static StudentGroupResponse FromEntity(StudentGroup studentGroup)
		{
			return new StudentGroupResponse(
				studentGroup.Id,
				studentGroup.Name,
				studentGroup.Capacity,
				studentGroup.StudyBlockId,
				studentGroup.Assignments.Count);
		}
	}
}
