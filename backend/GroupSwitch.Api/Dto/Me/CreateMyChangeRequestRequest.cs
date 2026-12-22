using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.Me
{
	// The student identity is never part of the body: it comes from the JWT.
	public class CreateMyChangeRequestRequest
	{
		public const int MinimumId = 1;
		public const int MaximumReasonLength = 1000;

		[Range(MinimumId, int.MaxValue)]
		public int StudyBlockId { get; set; }

		[Range(MinimumId, int.MaxValue)]
		public int TargetGroupId { get; set; }

		[Required(AllowEmptyStrings = false)]
		[MaxLength(MaximumReasonLength)]
		public string Reason { get; set; } = string.Empty;
	}
}
