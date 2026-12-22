using GroupSwitch.Data.Entities.Enums;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Xunit;

namespace GroupSwitch.Tests.Api
{
	// Self-service admin account management: PUT/DELETE api/admins/me always act on the caller's own
	// id from the JWT, never on an id taken from the URL.
	public class AdminsSelfServiceAuthorizationTests : IClassFixture<GroupSwitchApiFactory>
	{
		private const string BearerScheme = "Bearer";
		private const string MeRoute = "/api/admins/me";

		private readonly HttpClient _client;
		private readonly TestTokens _tokens;

		public AdminsSelfServiceAuthorizationTests(GroupSwitchApiFactory factory)
		{
			_client = factory.CreateClient();
			_tokens = new TestTokens(factory.Services);
		}

		[Fact]
		public async Task UpdateMe_Should_Return401_When_NoTokenIsSent()
		{
			HttpResponseMessage response = await _client.PutAsJsonAsync(MeRoute, new { email = "a@test.local", firstName = "A", lastName = "B" });

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task UpdateMe_Should_Return403_When_CallerIsStudent()
		{
			AuthenticateAs(UserRole.Student);

			HttpResponseMessage response = await _client.PutAsJsonAsync(MeRoute, new { email = "a@test.local", firstName = "A", lastName = "B" });

			Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
		}

		[Fact]
		public async Task DeleteMe_Should_Return401_When_NoTokenIsSent()
		{
			HttpResponseMessage response = await _client.DeleteAsync(MeRoute);

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task DeleteMe_Should_Return403_When_CallerIsStudent()
		{
			AuthenticateAs(UserRole.Student);

			HttpResponseMessage response = await _client.DeleteAsync(MeRoute);

			Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
		}

		private void AuthenticateAs(UserRole role)
		{
			_client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, _tokens.CreateValidToken(role));
		}
	}
}
