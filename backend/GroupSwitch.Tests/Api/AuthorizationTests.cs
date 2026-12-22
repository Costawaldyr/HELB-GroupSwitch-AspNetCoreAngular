using GroupSwitch.Data.Entities.Enums;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Xunit;

namespace GroupSwitch.Tests.Api
{
	public class AuthorizationTests : IClassFixture<GroupSwitchApiFactory>
	{
		private const string MeRoute = "/api/auth/me";
		private const string AdminsRoute = "/api/admins";
		private const string BearerScheme = "Bearer";
		private const string DefaultPassword = "Password123!";
		private const string EmailDomain = "test.local";

		private readonly HttpClient _client;
		private readonly TestTokens _tokens;

		public AuthorizationTests(GroupSwitchApiFactory factory)
		{
			_client = factory.CreateClient();
			_tokens = new TestTokens(factory.Services);
		}

		[Fact]
		public async Task Me_Should_Return401_When_NoTokenIsSent()
		{
			HttpResponseMessage response = await _client.GetAsync(MeRoute);

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task Me_Should_Return200_When_TokenIsValid()
		{
			UseToken(_tokens.CreateValidToken(UserRole.Student));

			HttpResponseMessage response = await _client.GetAsync(MeRoute);

			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		}

		[Fact]
		public async Task Me_Should_Return401_When_TokenIsExpired()
		{
			UseToken(_tokens.CreateExpiredToken(UserRole.Student));

			HttpResponseMessage response = await _client.GetAsync(MeRoute);

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task Me_Should_Return401_When_TokenIsSignedWithForeignKey()
		{
			UseToken(_tokens.CreateTokenSignedWithForeignKey(UserRole.Admin));

			HttpResponseMessage response = await _client.GetAsync(MeRoute);

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task CreateAdmin_Should_Return401_When_RoleClaimIsTampered()
		{
			UseToken(_tokens.CreateStudentTokenTamperedToAdmin());

			HttpResponseMessage response = await _client.PostAsJsonAsync(AdminsRoute, CreateAdminBody("tampered"));

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task CreateAdmin_Should_Return403_When_CallerIsStudent()
		{
			UseToken(_tokens.CreateValidToken(UserRole.Student));

			HttpResponseMessage response = await _client.PostAsJsonAsync(AdminsRoute, CreateAdminBody("student-attempt"));

			Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
		}

		[Fact]
		public async Task CreateAdmin_Should_Return201_When_CallerIsAdmin()
		{
			UseToken(_tokens.CreateValidToken(UserRole.Admin));

			HttpResponseMessage response = await _client.PostAsJsonAsync(AdminsRoute, CreateAdminBody("new-admin"));

			Assert.Equal(HttpStatusCode.Created, response.StatusCode);
		}

		[Fact]
		public async Task CreateAdmin_Should_Return401_When_NoTokenIsSent()
		{
			HttpResponseMessage response = await _client.PostAsJsonAsync(AdminsRoute, CreateAdminBody("anonymous"));

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		private void UseToken(string token)
		{
			_client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, token);
		}

		private static object CreateAdminBody(string username)
		{
			return new
			{
				username,
				email = $"{username}@{EmailDomain}",
				firstName = "Test",
				lastName = "Admin",
				password = DefaultPassword
			};
		}
	}
}