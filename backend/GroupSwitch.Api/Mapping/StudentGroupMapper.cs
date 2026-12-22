using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities;
using System.Collections.Generic;
using System.Linq;
using GroupSwitch.Api.Dto.Groups;
using GroupSwitch.Business.Groups.Models;

namespace GroupSwitch.Api.Mapping
{
	public class StudentGroupMapper
	{
		public NewStudentGroup ToNewStudentGroup(CreateStudentGroupRequest request)
		{
			return new NewStudentGroup(request.StudyBlockId, request.Name, request.Capacity);
		}

		public StudentGroupUpdate ToStudentGroupUpdate(UpdateStudentGroupRequest request)
		{
			return new StudentGroupUpdate(request.Name, request.Capacity);
		}

		public StudentGroupResponse ToResponse(StudentGroup studentGroup)
		{
			return StudentGroupResponse.FromEntity(studentGroup);
		}

		public IReadOnlyList<StudentGroupResponse> ToResponses(IReadOnlyList<StudentGroup> studentGroups)
		{
			return studentGroups.Select(ToResponse).ToList();
		}
	}
}