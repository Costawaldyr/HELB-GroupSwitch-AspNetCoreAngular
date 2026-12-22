using GroupSwitch.Data.Entities;
using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.Students
{
	public class UpdateStudentRequest
	{
		[Required]
		[MaxLength(Student.StudentNumberMaxLength)]
		public string StudentNumber { get; set; } = string.Empty;

		[Required]
		[EmailAddress]
		[MaxLength(User.EmailMaxLength)]
		public string Email { get; set; } = string.Empty;

		[Required]
		[MaxLength(User.NameMaxLength)]
		public string FirstName { get; set; } = string.Empty;

		[Required]
		[MaxLength(User.NameMaxLength)]
		public string LastName { get; set; } = string.Empty;
	}
}
