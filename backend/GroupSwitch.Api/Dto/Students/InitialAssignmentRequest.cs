using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.Students
{
	public class InitialAssignmentRequest
	{

		public const int MinimumId = 1;

		[Range(MinimumId, int.MaxValue)]
		public int StudyBlockId { get; set; }

		[Range(MinimumId, int.MaxValue)]
		public int StudentGroupId { get; set; }
	}
}
