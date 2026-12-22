using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Assignments.Exceptions
{
	public class AssignmentNotFoundException : Exception
	{
		public AssignmentNotFoundException(int studentId, int studyBlockId) : base($"Student {studentId} has no assignment for block {studyBlockId}.")
		{
		}
	}
}
