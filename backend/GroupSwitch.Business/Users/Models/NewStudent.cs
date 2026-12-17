using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Users.Models
{
	public record NewStudent(
		string StudentNumber,
		string Username,
		string Email,
		string FirstName,
		string LastName,
		string Password
	);
}
