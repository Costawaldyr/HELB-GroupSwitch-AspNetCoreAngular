using GroupSwitch.Data.Entities;
using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.student
{
	public class CreateStudentGroupRequest
	{
		public const int MinimumCapacity = 1;

		public int StudyBlockId { get; set; }

		[Required]
		[MaxLength(StudentGroup.NameMaxLength)]
		public string Name { get; set; } = string.Empty;

		[Range(MinimumCapacity, int.MaxValue)]
		public int Capacity { get; set; }
	}
}
