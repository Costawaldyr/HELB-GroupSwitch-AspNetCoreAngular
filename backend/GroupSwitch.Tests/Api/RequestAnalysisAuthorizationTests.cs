using GroupSwitch.Data.Entities.Enums;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Xunit;

namespace GroupSwitch.Tests.Api
{
	public class RequestAnalysisAuthorizationTests : IClassFixture<GroupSwitchApiFactory>
	{
		private const string BearerScheme = "Bearer";
		private const string AnalysisRoute = "/api/change-requests/1/analysis";

		private readonly HttpClient _client;
		private readonly TestTokens _tokens;

		public RequestAnalysisAuthorizationTests(GroupSwitchApiFactory factory)
		{
			_client = factory.CreateClient();
			_tokens = new TestTokens(factory.Services);
		}

		[Fact]
		public async Task Analysis_Should_Return401_When_NoTokenIsSent()
		{
			HttpResponseMessage response = await _client.PostAsync(AnalysisRoute, null);

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task Analysis_Should_Return403_When_CallerIsStudent()
		{
			_client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, _tokens.CreateValidToken(UserRole.Student));

			HttpResponseMessage response = await _client.PostAsync(AnalysisRoute, null);

			Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
		}

		[Fact]
		public async Task Analysis_Should_Return404_When_AdminAsksForUnknownRequest()
		{
			_client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, _tokens.CreateValidToken(UserRole.Admin));

			HttpResponseMessage response = await _client.PostAsync("/api/change-requests/999999/analysis", null);

			Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
		}
	}
}
