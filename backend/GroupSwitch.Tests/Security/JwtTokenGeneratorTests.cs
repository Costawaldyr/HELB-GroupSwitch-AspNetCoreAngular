using GroupSwitch.Api.Security;
using GroupSwitch.Business.Auth.Services;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Entities.Enums;
using Microsoft.IdentityModel.Tokens;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace GroupSwitch.Tests.Security
{
	public class JwtTokenGeneratorTests
	{
		private const string ValidIssuer = "GroupSwitch";
		private const string ValidAudience = "GroupSwitch.Client";
		private const string ValidKey = "this-is-a-test-key-with-more-than-32-bytes!!";
		private const string ForeignKey = "this-is-another-key-that-is-not-ours-32!!!";
		private const int ExpirationMinutes = 60;
		private const int ExpirationToleranceSeconds = 5;

		private readonly JwtSettings _jwtSettings = new JwtSettings
		{
			Key = ValidKey,
			Issuer = ValidIssuer,
			Audience = ValidAudience,
			ExpirationMinutes = ExpirationMinutes
		};

		private readonly JwtTokenGenerator _jwtTokenGenerator;

		public JwtTokenGeneratorTests()
		{
			_jwtTokenGenerator = new JwtTokenGenerator(_jwtSettings);
		}

		[Fact]
		public void GenerateToken_Should_ContainAdminRole_When_UserIsAdmin()
		{
			User admin = CreateUser(UserRole.Admin);

			GeneratedToken generatedToken = _jwtTokenGenerator.GenerateToken(admin);

			JwtSecurityToken jwtSecurityToken = new JwtSecurityTokenHandler().ReadJwtToken(generatedToken.Value);
			string? roleClaim = jwtSecurityToken.Claims.FirstOrDefault(claim => claim.Type == ClaimTypes.Role)?.Value;

			Assert.Equal(UserRole.Admin.ToString(), roleClaim);
		}

		[Fact]
		public void GenerateToken_Should_ContainDifferentJti_When_CalledTwice()
		{
			User admin = CreateUser(UserRole.Admin);

			GeneratedToken firstToken = _jwtTokenGenerator.GenerateToken(admin);
			GeneratedToken secondToken = _jwtTokenGenerator.GenerateToken(admin);

			string? firstJti = new JwtSecurityTokenHandler().ReadJwtToken(firstToken.Value).Id;
			string? secondJti = new JwtSecurityTokenHandler().ReadJwtToken(secondToken.Value).Id;

			Assert.NotNull(firstJti);
			Assert.NotEqual(firstJti, secondJti);
		}

		[Fact]
		public void GenerateToken_Should_ExpireAfterConfiguredMinutes_When_CalledNow()
		{
			DateTime before = DateTime.UtcNow;
			User admin = CreateUser(UserRole.Admin);

			GeneratedToken generatedToken = _jwtTokenGenerator.GenerateToken(admin);

			DateTime expectedExpiry = before.AddMinutes(ExpirationMinutes);
			TimeSpan difference = generatedToken.ExpiresAtUtc - expectedExpiry;
			Assert.True(Math.Abs(difference.TotalSeconds) <= ExpirationToleranceSeconds);
		}

		[Fact]
		public async Task GenerateToken_Should_BeValid_When_SignedWithConfiguredKey()
		{
			User admin = CreateUser(UserRole.Admin);
			GeneratedToken generatedToken = _jwtTokenGenerator.GenerateToken(admin);

			TokenValidationParameters validationParameters = CreateValidationParameters(ValidKey);
			TokenValidationResult result = await new JwtSecurityTokenHandler()
				.ValidateTokenAsync(generatedToken.Value, validationParameters);

			Assert.True(result.IsValid);
		}

		[Fact]
		public async Task GenerateToken_Should_BeInvalid_When_ValidatedWithForeignKey()
		{
			User admin = CreateUser(UserRole.Admin);
			GeneratedToken generatedToken = _jwtTokenGenerator.GenerateToken(admin);

			TokenValidationParameters validationParameters = CreateValidationParameters(ForeignKey);
			TokenValidationResult result = await new JwtSecurityTokenHandler()
				.ValidateTokenAsync(generatedToken.Value, validationParameters);

			Assert.False(result.IsValid);
		}

		private static User CreateUser(UserRole role)
		{
			return new User
			{
				Username = "admin",
				Email = "admin@test.local",
				FirstName = "Test",
				LastName = "Admin",
				Role = role
			};
		}

		private static TokenValidationParameters CreateValidationParameters(string key)
		{
			return new TokenValidationParameters
			{
				ValidateIssuer = true,
				ValidIssuer = ValidIssuer,
				ValidateAudience = true,
				ValidAudience = ValidAudience,
				ValidateLifetime = true,
				ValidateIssuerSigningKey = true,
				IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
				ClockSkew = TimeSpan.Zero
			};
		}
	}
}