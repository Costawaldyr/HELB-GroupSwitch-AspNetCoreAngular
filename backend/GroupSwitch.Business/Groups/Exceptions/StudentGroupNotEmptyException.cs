using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Groups.Exceptions
{
	public class StudentGroupNotEmptyException : Exception
	{
		public StudentGroupNotEmptyException(int id) : base($"Group {id} still has students assigned and cannot be deleted.")
		{
		}
	}
}
