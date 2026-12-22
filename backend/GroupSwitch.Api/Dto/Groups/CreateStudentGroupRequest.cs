using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.Groups
{
	public class CreateStudentGroupRequest
	{
		public const int MinimumStudyBlockId = 1;

		[Range(MinimumStudyBlockId, int.MaxValue)]
		public int StudyBlockId { get; set; }

		[Required(AllowEmptyStrings = false)]
		[MaxLength(StudentGroupValidationRules.NameMaxLength)]
		public string Name { get; set; } = string.Empty;

		[Range(StudentGroupValidationRules.MinimumCapacity, StudentGroupValidationRules.MaximumCapacity)]
		public int Capacity { get; set; }
	}
}