namespace GroupSwitch.Api.Security;

public class AdminSeedSettings
{
    public const string SectionName = "AdminSeed";

    public string Username { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
        {
            throw new InvalidOperationException("AdminSeed:Username and AdminSeed:Password are required.");
        }
    }
}