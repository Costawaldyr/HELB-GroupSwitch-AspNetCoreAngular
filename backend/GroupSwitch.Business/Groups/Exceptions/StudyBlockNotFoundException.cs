using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Groups.Exceptions
{
	public class StudyBlockNotFoundException : Exception
	{
		public StudyBlockNotFoundException(int id) : base($"Study block {id} was not found.")
		{
		}
	}
}
