using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Requests.Exceptions
{
	public class ChangeRequestNotFoundException : Exception
	{
		public ChangeRequestNotFoundException(int changeRequestId) : base($"Change request {changeRequestId} was not found.")
		{
		}
	}
}
