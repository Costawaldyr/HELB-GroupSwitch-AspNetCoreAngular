using GroupSwitch.Data.Entities;
using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.student
{
	public class StudyBlockRequest
	{
		[Required]
		[MaxLength(StudyBlock.NameMaxLength)]
		public string Name { get; set; } = string.Empty;
	}
}
