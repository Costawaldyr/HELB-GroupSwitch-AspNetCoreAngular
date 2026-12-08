using GroupSwitch.Data.Entities.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Tests.Api
{
	public class AuthorizationTests : IClassFixture<GroupSwitchApiFactory>
	{
		private const string MeRoute = "/api/auth/me";
		private const string UsersRoute = "/api/users";
		private const string BearerScheme = "Bearer";

		private readonly HttpClient _client;
		private readonly TestTokens _tokens;

		public AuthorizationTests(GroupSwitchApiFactory factory)
		{
			_client = factory.CreateClient();
			_tokens = new TestTokens(factory.Services);
		}

		[Fact]
		public async Task Method_Should_Return401_When_NoTokenIsSent()
		{
			var response = await _client.GetAsync(MeRoute);

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task Method_Should_Return200_When_TokenIsValid()
		{
			UseToken(_tokens.CreateValidToken(UserRole.Student));

			var response = await _client.GetAsync(MeRoute);

			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		}

		[Fact]
		public async Task Method_Should_Return401_When_TokenIsExpired()
		{
			UseToken(_tokens.CreateExpiredToken(UserRole.Student));

			var response = await _client.GetAsync(MeRoute);

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task Method_Should_Return401_When_TokenIsSignedWithForeignKey()
		{
			UseToken(_tokens.CreateTokenSignedWithForeignKey(UserRole.Admin));

			var response = await _client.GetAsync(MeRoute);

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task CreateUser_Should_Return401_When_RoleClaimIsTampered()
		{
			UseToken(_tokens.CreateStudentTokenTamperedToAdmin());

			var response = await _client.PostAsJsonAsync(UsersRoute, CreateUserBody("tampered", UserRole.Admin));

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task CreateUser_Should_Return403_When_CallerIsStudent()
		{
			UseToken(_tokens.CreateValidToken(UserRole.Student));

			var response = await _client.PostAsJsonAsync(UsersRoute, CreateUserBody("student-attempt", UserRole.Admin));

			Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
		}

		[Fact]
		public async Task CreateUser_Should_Return201_When_CallerIsAdmin()
		{
			UseToken(_tokens.CreateValidToken(UserRole.Admin));

			var response = await _client.PostAsJsonAsync(UsersRoute, CreateUserBody("new-student", UserRole.Student));

			Assert.Equal(HttpStatusCode.Created, response.StatusCode);
		}

		[Fact]
		public async Task CreateUser_Should_Return401_When_NoTokenIsSent()
		{
			var response = await _client.PostAsJsonAsync(UsersRoute, CreateUserBody("anonymous", UserRole.Admin));

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		private void UseToken(string token)
		{
			_client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, token);
		}

		private static object CreateUserBody(string username, UserRole role)
		{
			return new
			{
				username,
				email = $"{username}@test.local",
				firstName = "Test",
				lastName = "User",
				password = "Password123!",
				role = role.ToString()
			};
		}
	}
}
