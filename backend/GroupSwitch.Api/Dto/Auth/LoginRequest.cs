using GroupSwitch.Data.Entities;
using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.Auth
{
    public class LoginRequest
    {
        public const int PasswordMaxLength = 128;

        [Required]
        [MaxLength(User.UsernameMaxLength)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [MaxLength(PasswordMaxLength)]
        public string Password { get; set; } = string.Empty;
    }
}
