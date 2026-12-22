using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Queries;
using System.Collections.Generic;
using System.Linq;
using GroupSwitch.Api.Dto.Common;
using GroupSwitch.Api.Dto.Students;

namespace GroupSwitch.Api.Mapping
{
	public class StudentMapper
	{
		public NewStudent ToNewStudent(CreateStudentRequest request)
		{
			IReadOnlyList<NewAssignment> assignments = request.Assignments
				.Select(assignment => new NewAssignment(assignment.StudyBlockId, assignment.StudentGroupId))
				.ToList();

			return new NewStudent(
				request.StudentNumber,
				request.Username,
				request.Email,
				request.FirstName,
				request.LastName,
				request.Password,
				assignments
			);
		}

		public StudentUpdate ToStudentUpdate(UpdateStudentRequest request)
		{
			return new StudentUpdate(request.StudentNumber, request.Email, request.FirstName, request.LastName);
		}

		public StudentResponse ToResponse(Student student)
		{
			return StudentResponse.FromEntity(student);
		}

		public PagedResponse<StudentResponse> ToPagedResponse(PagedResult<Student> result, StudentListQuery query)
		{
			IReadOnlyList<StudentResponse> items = result.Items.Select(ToResponse).ToList();

			return new PagedResponse<StudentResponse>(items, result.TotalCount, query.Page, query.PageSize);
		}
	}
}