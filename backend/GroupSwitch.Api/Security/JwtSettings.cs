using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace GroupSwitch.Api.Security
{
    public class JwtSettings
    {
        public const string SectionName = "Jwt";
        public const int MinimumKeyLengthInBytes = 32;

        public string Key { get; init; } = string.Empty;
        public string Issuer { get; init; } = string.Empty;
        public string Audience { get; init; } = string.Empty;
        public int ExpirationMinutes { get; init; }

        public void Validate()
        {
            if (Encoding.UTF8.GetByteCount(Key) < MinimumKeyLengthInBytes)
            {
                throw new InvalidOperationException($"Jwt:Key must contain at least {MinimumKeyLengthInBytes} bytes.");
            }

            if (string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience))
            {
                throw new InvalidOperationException("Jwt:Issuer and Jwt:Audience are required.");
            }

            if (ExpirationMinutes <= 0)
            {
                throw new InvalidOperationException("Jwt:ExpirationMinutes must be positive.");
            }
        }

        public SymmetricSecurityKey CreateSigningKey()
        {
            return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key));
        }
    }
}
