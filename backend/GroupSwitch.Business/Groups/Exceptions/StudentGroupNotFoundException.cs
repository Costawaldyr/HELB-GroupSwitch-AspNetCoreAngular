using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Groups.Exceptions
{
	public class StudentGroupNotFoundException : Exception
	{
		public StudentGroupNotFoundException(int id) : base($"Group {id} was not found.")
		{
		}
	}
}
