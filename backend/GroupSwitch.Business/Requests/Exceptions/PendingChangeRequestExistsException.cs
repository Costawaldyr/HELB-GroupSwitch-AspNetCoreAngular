using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Requests.Exceptions
{
	public class PendingChangeRequestExistsException : Exception
	{
		public PendingChangeRequestExistsException(int studentId, int studyBlockId)
			: base($"Student {studentId} already has a pending change request for block {studyBlockId}.")
		{
		}
	}
}
