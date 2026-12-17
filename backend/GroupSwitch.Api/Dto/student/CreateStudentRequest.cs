using GroupSwitch.Data.Entities;
using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.student
{
	public class CreateStudentRequest
	{
		public const int PasswordMinLength = 8;
		public const int PasswordMaxLength = 128;

		[Required]
		[MaxLength(Student.StudentNumberMaxLength)]
		public string StudentNumber { get; set; } = string.Empty;

		[Required]
		[MaxLength(User.UsernameMaxLength)]
		public string Username { get; set; } = string.Empty;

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

		[Required]
		[MinLength(PasswordMinLength)]
		[MaxLength(PasswordMaxLength)]
		public string Password { get; set; } = string.Empty;
	}
}
