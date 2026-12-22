using GroupSwitch.Data.Entities;
using System.Collections.Generic;
using System.Linq;
using GroupSwitch.Api.Dto.Assignments;
using GroupSwitch.Api.Dto.Categories;

namespace GroupSwitch.Api.Dto.Students
{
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
			User account = NavigationGuard.Loaded(student.User, nameof(Student.User));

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