using GroupSwitch.Data.Entities;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace GroupSwitch.Api.Security
{
    public class JwtTokenGenerator
    {
        private readonly JwtSettings _jwtSettings;

        public JwtTokenGenerator(JwtSettings jwtSettings)
        {
            _jwtSettings = jwtSettings;
        }

        public GeneratedToken GenerateToken(User user)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role.ToString())
            };

			var now = DateTime.UtcNow;
			var expiresAtUtc = now.AddMinutes(_jwtSettings.ExpirationMinutes);
			var token = new JwtSecurityToken(
				issuer: _jwtSettings.Issuer,
				audience: _jwtSettings.Audience,
				claims: claims,
				notBefore: now,
				expires: expiresAtUtc,
				signingCredentials: new SigningCredentials(_jwtSettings.CreateSigningKey(), SecurityAlgorithms.HmacSha256)
			);

			return new GeneratedToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAtUtc); ;
        }
    }
}
