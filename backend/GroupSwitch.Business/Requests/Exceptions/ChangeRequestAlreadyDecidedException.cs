using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Requests.Exceptions
{
	public class ChangeRequestAlreadyDecidedException : Exception
	{
		public ChangeRequestAlreadyDecidedException(int changeRequestId) : base($"Change request {changeRequestId} has already been decided.")
		{
		}
	}
}
