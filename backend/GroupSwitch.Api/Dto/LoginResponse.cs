namespace GroupSwitch.Api.Dto
{
	public record LoginResponse(string Token, DateTime ExpiresAtUtc, string Username, string FirstName, string LastName, string Role);
}
