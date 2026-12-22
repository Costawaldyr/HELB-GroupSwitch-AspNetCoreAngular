using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Groups.Exceptions
{
	public class InvalidCapacityException : Exception
	{
		public InvalidCapacityException(int capacity) : base($"Capacity must be at least 1. Received {capacity}.")
		{
		}
	}
}
