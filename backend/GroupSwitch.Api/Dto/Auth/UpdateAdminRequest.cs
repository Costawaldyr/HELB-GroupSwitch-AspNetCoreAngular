using GroupSwitch.Data.Entities;
using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.Auth
{
    public class UpdateAdminRequest
    {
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
