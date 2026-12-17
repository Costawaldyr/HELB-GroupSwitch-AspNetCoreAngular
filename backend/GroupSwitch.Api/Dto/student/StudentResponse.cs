using GroupSwitch.Data.Entities;

namespace GroupSwitch.Api.Dto.student
{
	public record AssignmentResponse(int StudyBlockId, string StudyBlockName, int StudentGroupId, string StudentGroupName)
	{
		public static AssignmentResponse FromEntity(Assignment assignment)
		{
			var studyBlock = NavigationGuard.Loaded(assignment.StudyBlock, nameof(Assignment.StudyBlock));
			var studentGroup = NavigationGuard.Loaded(assignment.StudentGroup, nameof(Assignment.StudentGroup));

			return new AssignmentResponse(studyBlock.Id, studyBlock.Name, studentGroup.Id, studentGroup.Name);
		}
	}

	public record VirtualCategoryResponse(int Id, string Code, string Name)
	{
		public static VirtualCategoryResponse FromEntity(VirtualCategory category)
		{
			return new VirtualCategoryResponse(category.Id, category.Code, category.Name);
		}
	}

	public record StudentResponse(
		int Id,
		string StudentNumber,
		string Username,
		string FirstName,
		string LastName,
		string Email,
		IReadOnlyList<AssignmentResponse> Assignments,
		IReadOnlyList<VirtualCategoryResponse> VirtualCategories)
	{
		public static StudentResponse FromEntity(Student student)
		{
			var account = NavigationGuard.Loaded(student.User, nameof(Student.User));

			return new StudentResponse(
				student.Id,
				student.StudentNumber,
				account.Username,
				account.FirstName,
				account.LastName,
				account.Email,
				student.Assignments.Select(AssignmentResponse.FromEntity).ToList(),
				student.VirtualCategories.Select(VirtualCategoryResponse.FromEntity).ToList());
		}
	}
}
