using GroupSwitch.Api.Security;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Entities.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace GroupSwitch.Tests.Api
{
	public class TestTokens
	{
		private const string ForeignSigningKey = "a-different-key-that-the-api-does-not-know-9876543210";
		private const string StudentRole = "\"Student\"";
		private const string AdminRole = "\"Admin\"";
		private const char TokenSeparator = '.';
		private const int PayloadIndex = 1;

		private readonly JwtSettings _jwtSettings;
		private readonly JwtTokenGenerator _jwtTokenGenerator;

		public TestTokens(IServiceProvider services)
		{
			_jwtSettings = services.GetRequiredService<JwtSettings>();
			_jwtTokenGenerator = services.GetRequiredService<JwtTokenGenerator>();
		}

		public string CreateValidToken(UserRole role)
		{
			var user = new User { Username = $"test-{role}", Role = role };
			return _jwtTokenGenerator.GenerateToken(user).Value;
		}

		public string CreateExpiredToken(UserRole role)
		{
			var now = DateTime.UtcNow;
			return WriteToken(role, now.AddHours(-2), now.AddHours(-1), _jwtSettings.CreateSigningKey());
		}

		public string CreateTokenSignedWithForeignKey(UserRole role)
		{
			var now = DateTime.UtcNow;
			var foreignKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ForeignSigningKey));
			return WriteToken(role, now, now.AddHours(1), foreignKey);
		}

		public string CreateStudentTokenTamperedToAdmin()
		{
			var parts = CreateValidToken(UserRole.Student).Split(TokenSeparator);
			var payloadJson = Base64UrlEncoder.Decode(parts[PayloadIndex]);
			parts[PayloadIndex] = Base64UrlEncoder.Encode(payloadJson.Replace(StudentRole, AdminRole));
			return string.Join(TokenSeparator, parts);
		}

		private string WriteToken(UserRole role, DateTime notBefore, DateTime expires, SecurityKey signingKey)
		{
			var claims = new[]
			{
			new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
			new Claim(ClaimTypes.Name, $"test-{role}"),
			new Claim(ClaimTypes.Role, role.ToString())
		};

			var token = new JwtSecurityToken(
				issuer: _jwtSettings.Issuer,
				audience: _jwtSettings.Audience,
				claims: claims,
				notBefore: notBefore,
				expires: expires,
				signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

			return new JwtSecurityTokenHandler().WriteToken(token);
		}
	}
}
