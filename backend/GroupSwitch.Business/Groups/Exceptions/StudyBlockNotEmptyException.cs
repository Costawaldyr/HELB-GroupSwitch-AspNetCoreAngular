using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Groups.Exceptions
{
	public class StudyBlockNotEmptyException : Exception
	{
		public StudyBlockNotEmptyException(int id) : base($"Study block {id} still contains groups and cannot be deleted.")
		{
		}
	}
}
