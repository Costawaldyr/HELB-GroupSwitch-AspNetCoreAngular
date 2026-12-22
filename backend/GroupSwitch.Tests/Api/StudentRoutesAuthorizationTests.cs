using GroupSwitch.Data.Entities.Enums;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Xunit;

namespace GroupSwitch.Tests.Api
{
	public class StudentRoutesAuthorizationTests : IClassFixture<GroupSwitchApiFactory>
	{
		private const string BearerScheme = "Bearer";

		private readonly HttpClient _client;
		private readonly TestTokens _tokens;

		public StudentRoutesAuthorizationTests(GroupSwitchApiFactory factory)
		{
			_client = factory.CreateClient();
			_tokens = new TestTokens(factory.Services);
		}

		[Theory]
		[InlineData("/api/me/assignments")]
		[InlineData("/api/me/requests")]
		[InlineData("/api/me/study-blocks/1/groups")]
		public async Task StudentRoutes_Should_Return401_When_NoTokenIsSent(string route)
		{
			HttpResponseMessage response = await _client.GetAsync(route);

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task CancelRequest_Should_Return403_When_CallerIsAdmin()
		{
			_client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, _tokens.CreateValidToken(UserRole.Admin));

			HttpResponseMessage response = await _client.PostAsync("/api/me/requests/1/cancel", null);

			Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
		}

		[Fact]
		public async Task CancelRequest_Should_Return401_When_NoTokenIsSent()
		{
			HttpResponseMessage response = await _client.PostAsync("/api/me/requests/1/cancel", null);

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Theory]
		[InlineData("/api/me/assignments")]
		[InlineData("/api/me/requests")]
		[InlineData("/api/me/study-blocks/1/groups")]
		public async Task StudentRoutes_Should_Return403_When_CallerIsAdmin(string route)
		{
			_client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, _tokens.CreateValidToken(UserRole.Admin));

			HttpResponseMessage response = await _client.GetAsync(route);

			Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
		}
	}
}
