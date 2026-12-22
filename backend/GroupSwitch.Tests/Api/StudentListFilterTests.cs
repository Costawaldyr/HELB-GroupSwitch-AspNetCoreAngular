using GroupSwitch.Data.Entities.Enums;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Xunit;

namespace GroupSwitch.Tests.Api
{
	// Regression test: filtering students by studyBlockIds used to throw a 500 (a captured int[]
	// evaluated with Enumerable.Contains crashes the EF Core expression interpreter on .NET 9+).
	public class StudentListFilterTests : IClassFixture<GroupSwitchApiFactory>
	{
		private const string BearerScheme = "Bearer";

		private readonly HttpClient _client;
		private readonly TestTokens _tokens;

		public StudentListFilterTests(GroupSwitchApiFactory factory)
		{
			_client = factory.CreateClient();
			_tokens = new TestTokens(factory.Services);
		}

		[Fact]
		public async Task GetPage_Should_Return200_When_FilteredByStudyBlockIds()
		{
			_client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, _tokens.CreateValidToken(UserRole.Admin));

			HttpResponseMessage response = await _client.GetAsync("/api/students?page=1&pageSize=50&studyBlockIds=1");

			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		}
	}
}
