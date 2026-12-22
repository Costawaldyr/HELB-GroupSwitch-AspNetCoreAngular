using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Users.Exceptions
{
	public class StudentNotFoundException : Exception
	{
		public StudentNotFoundException(int id) : base($"Student '{id}' was not found.")
		{
		}

		public StudentNotFoundException(string identifier) : base($"Student '{identifier}' was not found.")
		{
		}
	}
}
