using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Users.Models
{
	public record NewAssignment(int StudyBlockId, int StudentGroupId);
	public record NewStudent(
		string StudentNumber,
		string Username,
		string Email,
		string FirstName,
		string LastName,
		string Password,
		IReadOnlyList<NewAssignment> Assignments
	);
}
