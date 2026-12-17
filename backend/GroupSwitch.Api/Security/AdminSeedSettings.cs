namespace GroupSwitch.Api.Security;

public class AdminSeedSettings
{
    public const string SectionName = "AdminSeed";
	public const int MinimumPasswordLength = 12;

    public string Username { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;


	public void Validate()
	{
		if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Email))
		{
			throw new InvalidOperationException("AdminSeed:Username and AdminSeed:Email are required.");
		}

		if (Password.Length < MinimumPasswordLength)
		{
			throw new InvalidOperationException($"AdminSeed:Password must contain at least {MinimumPasswordLength} characters.");
		}
	}
}