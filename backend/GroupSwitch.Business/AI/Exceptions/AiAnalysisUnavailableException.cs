using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.AI.Exceptions
{
	// The message is shown to the administrator: it must never contain provider details or secrets.
	public class AiAnalysisUnavailableException : Exception
	{
		public AiAnalysisUnavailableException(string message, Exception? innerException = null) : base(message, innerException)
		{
		}
	}
}
