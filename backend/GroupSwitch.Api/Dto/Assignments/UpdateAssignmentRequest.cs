using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.Assignments
{
	public class UpdateAssignmentRequest
	{
		public const int MinimumGroupId = 1;

		[Range(MinimumGroupId, int.MaxValue)]
		public int StudentGroupId { get; set; }
	}
}
