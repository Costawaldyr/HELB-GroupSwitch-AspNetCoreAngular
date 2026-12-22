using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Entities.Enums;
using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.Auth
{
    public class CreateAdminRequest
    {
        public const int PasswordMinLength = 8;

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
        [MaxLength(LoginRequest.PasswordMaxLength)]
        public string Password { get; set; } = string.Empty;

    }
}
