using GroupSwitch.Data.Entities.Enums;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Xunit;

namespace GroupSwitch.Tests.Api
{
	public class SwapsAuthorizationTests : IClassFixture<GroupSwitchApiFactory>
	{
		private const string BearerScheme = "Bearer";
		private const string ProposalsRoute = "/api/swaps/proposals";
		private const string ApplyRoute = "/api/swaps/apply";

		private readonly HttpClient _client;
		private readonly TestTokens _tokens;

		public SwapsAuthorizationTests(GroupSwitchApiFactory factory)
		{
			_client = factory.CreateClient();
			_tokens = new TestTokens(factory.Services);
		}

		[Fact]
		public async Task Proposals_Should_Return401_When_NoTokenIsSent()
		{
			HttpResponseMessage response = await _client.GetAsync(ProposalsRoute);

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task Proposals_Should_Return403_When_CallerIsStudent()
		{
			AuthenticateAs(UserRole.Student);

			HttpResponseMessage response = await _client.GetAsync(ProposalsRoute);

			Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
		}

		[Fact]
		public async Task Apply_Should_Return403_When_CallerIsStudent()
		{
			AuthenticateAs(UserRole.Student);

			HttpResponseMessage response = await _client.PostAsJsonAsync(ApplyRoute, new { changeRequestIds = new[] { 1, 2, 3 } });

			Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
		}

		[Fact]
		public async Task Proposals_Should_Return200_When_CallerIsAdmin()
		{
			AuthenticateAs(UserRole.Admin);

			HttpResponseMessage response = await _client.GetAsync(ProposalsRoute);

			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		}

		[Fact]
		public async Task Apply_Should_Return400_When_AdminSendsASingleRequest()
		{
			AuthenticateAs(UserRole.Admin);

			HttpResponseMessage response = await _client.PostAsJsonAsync(ApplyRoute, new { changeRequestIds = new[] { 1 } });

			Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
		}

		private void AuthenticateAs(UserRole role)
		{
			_client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, _tokens.CreateValidToken(role));
		}
	}
}
