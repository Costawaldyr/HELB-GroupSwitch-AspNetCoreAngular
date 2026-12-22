using GroupSwitch.Data.Entities.Enums;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Xunit;

namespace GroupSwitch.Tests.Api
{
	public class RequestTimetableAuthorizationTests : IClassFixture<GroupSwitchApiFactory>
	{
		private const string BearerScheme = "Bearer";
		private const string Route = "/api/change-requests/1/timetable-check";

		private readonly HttpClient _client;
		private readonly TestTokens _tokens;

		public RequestTimetableAuthorizationTests(GroupSwitchApiFactory factory)
		{
			_client = factory.CreateClient();
			_tokens = new TestTokens(factory.Services);
		}

		[Fact]
		public async Task TimetableCheck_Should_Return401_When_NoTokenIsSent()
		{
			HttpResponseMessage response = await _client.GetAsync(Route);

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task TimetableCheck_Should_Return403_When_CallerIsStudent()
		{
			_client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, _tokens.CreateValidToken(UserRole.Student));

			HttpResponseMessage response = await _client.GetAsync(Route);

			Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
		}

		[Fact]
		public async Task TimetableCheck_Should_Return404_When_AdminAsksForUnknownRequest()
		{
			_client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, _tokens.CreateValidToken(UserRole.Admin));

			HttpResponseMessage response = await _client.GetAsync("/api/change-requests/999999/timetable-check");

			Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
		}
	}
}
