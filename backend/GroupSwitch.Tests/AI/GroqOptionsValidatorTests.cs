using GroupSwitch.Business.AI.Providers.Groq;
using Microsoft.Extensions.Options;
using Xunit;

namespace GroupSwitch.Tests.AI
{
	public class GroqOptionsValidatorTests
	{
		private readonly GroqOptionsValidator _validator = new();

		[Fact]
		public void Validate_Should_Succeed_When_KeyIsProvidedAndDefaultsAreKept()
		{
			ValidateOptionsResult result = _validator.Validate(null, new GroqOptions { ApiKey = "test-key" });

			Assert.True(result.Succeeded);
		}

		[Fact]
		public void Validate_Should_Fail_When_ApiKeyIsMissing()
		{
			ValidateOptionsResult result = _validator.Validate(null, new GroqOptions());

			Assert.True(result.Failed);
			Assert.Contains(result.Failures!, failure => failure.Contains("Groq:ApiKey"));
		}

		[Theory]
		[InlineData("http://api.groq.com/openai/v1/")]
		[InlineData("https://api.groq.com/openai/v1")]
		[InlineData("not a url")]
		public void Validate_Should_Fail_When_BaseUrlIsNotAnHttpsAddressEndingWithSlash(string baseUrl)
		{
			ValidateOptionsResult result = _validator.Validate(null, new GroqOptions { ApiKey = "test-key", BaseUrl = baseUrl });

			Assert.True(result.Failed);
		}
	}
}
