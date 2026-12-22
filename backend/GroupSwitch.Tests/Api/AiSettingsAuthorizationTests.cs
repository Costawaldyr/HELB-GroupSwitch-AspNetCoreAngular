using GroupSwitch.Data.Entities.Enums;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Xunit;

namespace GroupSwitch.Tests.Api
{
	public class AiSettingsAuthorizationTests : IClassFixture<GroupSwitchApiFactory>
	{
		private const string BearerScheme = "Bearer";
		private const string Route = "/api/settings/ai";

		private readonly HttpClient _client;
		private readonly TestTokens _tokens;

		public AiSettingsAuthorizationTests(GroupSwitchApiFactory factory)
		{
			_client = factory.CreateClient();
			_tokens = new TestTokens(factory.Services);
		}

		[Fact]
		public async Task Settings_Should_Return401_When_NoTokenIsSent()
		{
			Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync(Route)).StatusCode);
			Assert.Equal(HttpStatusCode.Unauthorized, (await _client.PutAsJsonAsync(Route, new { provider = "Fake", model = "m" })).StatusCode);
			Assert.Equal(HttpStatusCode.Unauthorized, (await _client.DeleteAsync(Route)).StatusCode);
			Assert.Equal(HttpStatusCode.Unauthorized, (await _client.PostAsync(Route + "/test", null)).StatusCode);
		}

		[Fact]
		public async Task Settings_Should_Return403_When_CallerIsStudent()
		{
			Authenticate(UserRole.Student);

			Assert.Equal(HttpStatusCode.Forbidden, (await _client.GetAsync(Route)).StatusCode);
			Assert.Equal(HttpStatusCode.Forbidden, (await _client.PutAsJsonAsync(Route, new { provider = "Groq", model = "m", apiKey = "gsk_abcdefghijklmnop" })).StatusCode);
			Assert.Equal(HttpStatusCode.Forbidden, (await _client.DeleteAsync(Route)).StatusCode);
			Assert.Equal(HttpStatusCode.Forbidden, (await _client.PostAsync(Route + "/test", null)).StatusCode);
		}

		[Fact]
		public async Task Settings_Should_Return400_When_AdminSendsAMalformedKey()
		{
			Authenticate(UserRole.Admin);

			HttpResponseMessage response = await _client.PutAsJsonAsync(Route, new { provider = "Groq", model = "m", apiKey = "<gsk_abcdefghijklmnop>" });

			Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
		}

		[Fact]
		public async Task Settings_Should_NeverReturnTheApiKey_When_AdminReadsThem()
		{
			Authenticate(UserRole.Admin);

			HttpResponseMessage response = await _client.GetAsync(Route);
			string body = await response.Content.ReadAsStringAsync();

			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
			Assert.DoesNotContain("\"apiKey\"", body, StringComparison.OrdinalIgnoreCase);
			Assert.Contains("maskedApiKey", body);
		}

		private void Authenticate(UserRole role)
		{
			_client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, _tokens.CreateValidToken(role));
		}
	}
}
