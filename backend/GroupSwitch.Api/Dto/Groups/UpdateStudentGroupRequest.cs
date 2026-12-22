using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.Groups
{
	public class UpdateStudentGroupRequest
	{
		[Required]
		[MaxLength(StudentGroupValidationRules.NameMaxLength)]
		public string Name { get; set; } = string.Empty;

		[Range(StudentGroupValidationRules.MinimumCapacity, StudentGroupValidationRules.MaximumCapacity)]
		public int Capacity { get; set; }
	}
}