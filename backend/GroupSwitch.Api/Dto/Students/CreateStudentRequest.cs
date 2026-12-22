using GroupSwitch.Data.Entities;
using System.ComponentModel.DataAnnotations;
using GroupSwitch.Api.Dto.Auth;

namespace GroupSwitch.Api.Dto.Students
{
	public class CreateStudentRequest
	{
		public const int MaximumInitialAssignments = 20;


		[Required(AllowEmptyStrings = false)]
		[MaxLength(Student.StudentNumberMaxLength)]
		public string StudentNumber { get; set; } = string.Empty;

		[Required(AllowEmptyStrings = false)]
		[MaxLength(User.UsernameMaxLength)]
		public string Username { get; set; } = string.Empty;

		[Required(AllowEmptyStrings = false)]
		[EmailAddress]
		[MaxLength(User.EmailMaxLength)]
		public string Email { get; set; } = string.Empty;

		[Required(AllowEmptyStrings = false)]
		[MaxLength(User.NameMaxLength)]
		public string FirstName { get; set; } = string.Empty;

		[Required(AllowEmptyStrings = false)]
		[MaxLength(User.NameMaxLength)]
		public string LastName { get; set; } = string.Empty;

		[Required(AllowEmptyStrings = false)]
		[MinLength(PasswordRules.MinimumLength)]
		[MaxLength(PasswordRules.MaximumLength)]
		public string Password { get; set; } = string.Empty;

		[MaxLength(MaximumInitialAssignments)]
		public List<InitialAssignmentRequest> Assignments { get; set; } = new();
	}
}