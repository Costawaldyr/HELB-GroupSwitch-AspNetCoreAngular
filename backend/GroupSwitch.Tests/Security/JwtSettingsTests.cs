
using GroupSwitch.Api.Security;
using System;
using Xunit;

namespace GroupSwitch.Test.Security
{
	public class JwtSettingsTests
	{
		private const string ValidIssuer = "GroupSwitch";
		private const string ValidAudience = "GroupSwitch.Client";
		private const string ValidKey = "this-is-a-test-key-with-more-than-32-bytes!!";
		private const string TooShortKey = "short-key";
		private const int ValidExpirationMinutes = 60;
		private const int NonPositiveExpirationMinutes = 0;

		[Fact]
		public void Validate_Should_NotThrow_When_SettingsAreValid()
		{
			JwtSettings jwtSettings = CreateSettings(ValidKey, ValidExpirationMinutes);

			Exception? exception = Record.Exception(() => jwtSettings.Validate());

			Assert.Null(exception);
		}

		[Fact]
		public void Validate_Should_ThrowException_When_KeyIsShorterThanMinimum()
		{
			JwtSettings jwtSettings = CreateSettings(TooShortKey, ValidExpirationMinutes);

			Assert.ThrowsAny<Exception>(() => jwtSettings.Validate());
		}

		[Fact]
		public void Validate_Should_ThrowException_When_ExpirationIsNotPositive()
		{
			JwtSettings jwtSettings = CreateSettings(ValidKey, NonPositiveExpirationMinutes);

			Assert.ThrowsAny<Exception>(() => jwtSettings.Validate());
		}

		private static JwtSettings CreateSettings(string key, int expirationMinutes)
		{
			return new JwtSettings
			{
				Key = key,
				Issuer = ValidIssuer,
				Audience = ValidAudience,
				ExpirationMinutes = expirationMinutes
			};
		}
	}
}