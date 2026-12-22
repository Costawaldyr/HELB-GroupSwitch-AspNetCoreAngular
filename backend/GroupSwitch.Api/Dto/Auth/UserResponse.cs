using GroupSwitch.Data.Entities;

namespace GroupSwitch.Api.Dto.Auth
{
    public record UserResponse(Guid Id, string Username, string Email, string FirstName, string LastName, string Role)
    {
        public static UserResponse FromEntity(User user)
        {
            return new UserResponse(user.Id, user.Username, user.Email, user.FirstName, user.LastName, user.Role.ToString());
        }
    }
}
