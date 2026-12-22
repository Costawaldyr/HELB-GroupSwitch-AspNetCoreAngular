using GroupSwitch.Data.Entities.Enums;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Xunit;

namespace GroupSwitch.Tests.Api
{
	public class DistributionAuthorizationTests : IClassFixture<GroupSwitchApiFactory>
	{
		private const string BearerScheme = "Bearer";
		private const string PreviewRoute = "/api/distribution/preview";
		private const string ApplyRoute = "/api/distribution/apply";

		private readonly HttpClient _client;
		private readonly TestTokens _tokens;

		public DistributionAuthorizationTests(GroupSwitchApiFactory factory)
		{
			_client = factory.CreateClient();
			_tokens = new TestTokens(factory.Services);
		}

		[Fact]
		public async Task Preview_Should_Return401_When_NoTokenIsSent()
		{
			HttpResponseMessage response = await _client.PostAsJsonAsync(PreviewRoute, new { studyBlockId = 1 });

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task Preview_Should_Return403_When_CallerIsStudent()
		{
			AuthenticateAs(UserRole.Student);

			HttpResponseMessage response = await _client.PostAsJsonAsync(PreviewRoute, new { studyBlockId = 1 });

			Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
		}

		[Fact]
		public async Task Apply_Should_Return403_When_CallerIsStudent()
		{
			AuthenticateAs(UserRole.Student);

			HttpResponseMessage response = await _client.PostAsJsonAsync(ApplyRoute, new { studyBlockId = 1, seed = 1 });

			Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
		}

		[Fact]
		public async Task Preview_Should_Return404_When_AdminAsksForAnUnknownBlock()
		{
			AuthenticateAs(UserRole.Admin);

			HttpResponseMessage response = await _client.PostAsJsonAsync(PreviewRoute, new { studyBlockId = 999999 });

			Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
		}

		private void AuthenticateAs(UserRole role)
		{
			_client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, _tokens.CreateValidToken(role));
		}
	}
}
