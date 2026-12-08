using GroupSwitch.Data.Entities.Enums;

namespace GroupSwitch.Api.Security
{
    public static class Roles
    {
        public const string Student = nameof(UserRole.Student);
        public const string Admin = nameof(UserRole.Admin);
    }
}
