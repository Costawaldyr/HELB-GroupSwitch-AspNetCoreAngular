namespace GroupSwitch.Api.Dto.Auth
{
	public record LoginResponse(string Token, DateTime ExpiresAtUtc, string Username, string FirstName, string LastName, string Role);
}
