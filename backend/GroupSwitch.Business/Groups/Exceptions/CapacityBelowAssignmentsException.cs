using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Groups.Exceptions
{
	public class CapacityBelowAssignmentsException : Exception
	{
		public CapacityBelowAssignmentsException(int capacity, int assignedCount)
			: base($"Capacity {capacity} is lower than the {assignedCount} students already assigned.")
		{
		}
	}
}
