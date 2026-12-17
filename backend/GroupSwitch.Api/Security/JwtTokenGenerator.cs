using GroupSwitch.Data.Entities;
using Microsoft.IdentityModel.Tokens;
using System.Collections.Generic;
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
			DateTime now = DateTime.UtcNow;

			JwtSecurityToken token = new JwtSecurityToken(
				issuer: _jwtSettings.Issuer,
				audience: _jwtSettings.Audience,
				claims: CreateClaims(user),
				notBefore: now,
				expires: now.AddMinutes(_jwtSettings.ExpirationMinutes),
				signingCredentials: new SigningCredentials(_jwtSettings.CreateSigningKey(), SecurityAlgorithms.HmacSha256));

			return new GeneratedToken(new JwtSecurityTokenHandler().WriteToken(token), token.ValidTo);
		}

		private static IEnumerable<Claim> CreateClaims(User user)
		{
			yield return new Claim(ClaimTypes.NameIdentifier, user.Id.ToString());
			yield return new Claim(ClaimTypes.Name, user.Username);
			yield return new Claim(ClaimTypes.Role, user.Role.ToString());
			yield return new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString());
		}
	}
}