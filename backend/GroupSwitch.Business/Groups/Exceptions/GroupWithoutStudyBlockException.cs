using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Groups.Exceptions
{
	public class GroupWithoutStudyBlockException : Exception
	{
		public GroupWithoutStudyBlockException(int id) : base($"Group {id} is not attached to a study block.")
		{
		}
	}
}
