using GroupSwitch.Data.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;


namespace GroupSwitch.Data.Entities
{
    [Index(nameof(Username), IsUnique = true)]
    [Index(nameof(Email), IsUnique = true)]
    public class User
    {
        public const int UsernameMaxLength = 50;
        public const int EmailMaxLength = 100;
        public const int NameMaxLength = 100;
        public const int PasswordHashMaxLength = 256;

        public Guid Id { get; set; } = Guid.NewGuid();

        [MaxLength(UsernameMaxLength)]
        public string Username { get; set; } = string.Empty;

        [MaxLength(EmailMaxLength)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(NameMaxLength)]
        public string FirstName { get; set; } = string.Empty;

        [MaxLength(NameMaxLength)]
        public string LastName { get; set; } = string.Empty;

        [MaxLength(PasswordHashMaxLength)]
        public string PasswordHash { get; set; } = string.Empty;

        public UserRole Role { get; set; }
    }
}
