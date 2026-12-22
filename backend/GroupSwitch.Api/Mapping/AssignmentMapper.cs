using GroupSwitch.Data.Entities;
using System.Collections.Generic;
using System.Linq;
using GroupSwitch.Api.Dto.Assignments;

namespace GroupSwitch.Api.Mapping
{
	public class AssignmentMapper
	{
		public IReadOnlyList<AssignmentResponse> ToResponses(IEnumerable<Assignment> assignments)
		{
			return assignments.Select(AssignmentResponse.FromEntity).ToList();
		}
	}
}