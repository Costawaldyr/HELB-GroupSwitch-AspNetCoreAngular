using GroupSwitch.Api.Dto;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities.Enums;
using GroupSwitch.Data.Repositories.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Tests.Api
{
	public class LoginEndpointTests : IClassFixture<GroupSwitchApiFactory>, IAsyncLifetime
	{
		private const string LoginRoute = "/api/auth/login";
		private const string Username = "login-student";
		private const string Password = "Password123!";
		private const string WrongPassword = "WrongPassword!";
		private const string UnknownUsername = "nobody";

		private readonly GroupSwitchApiFactory _factory;
		private readonly HttpClient _client;

		public LoginEndpointTests(GroupSwitchApiFactory factory)
		{
			_factory = factory;
			_client = factory.CreateClient();
		}

		public async Task InitializeAsync()
		{
			using var scope = _factory.Services.CreateScope();
			var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
			var isUserAlreadyCreated = await userRepository.ExistsByUsernameAsync(Username, CancellationToken.None);
			if (isUserAlreadyCreated)
			{
				return;
			}

			var userService = scope.ServiceProvider.GetRequiredService<IUserService>();
			var student = new NewUser(Username, $"{Username}@test.local", "Login", "Student", Password, UserRole.Student);
			await userService.CreateUserAsync(student, CancellationToken.None);
		}

		public Task DisposeAsync()
		{
			return Task.CompletedTask;
		}

		[Fact]
		public async Task Login_Should_Return200WithToken_When_CredentialsAreValid()
		{
			var response = await _client.PostAsJsonAsync(LoginRoute, new { username = Username, password = Password });

			var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
			Assert.False(string.IsNullOrWhiteSpace(body?.Token));
		}

		[Fact]
		public async Task Login_Should_Return401_When_PasswordIsWrong()
		{
			var response = await _client.PostAsJsonAsync(LoginRoute, new { username = Username, password = WrongPassword });

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Fact]
		public async Task Login_Should_ReturnSameErrorMessage_When_UserIsUnknownOrPasswordIsWrong()
		{
			var wrongPasswordResponse = await _client.PostAsJsonAsync(LoginRoute, new { username = Username, password = WrongPassword });
			var unknownUserResponse = await _client.PostAsJsonAsync(LoginRoute, new { username = UnknownUsername, password = Password });

			var wrongPasswordMessage = await wrongPasswordResponse.Content.ReadAsStringAsync();
			var unknownUserMessage = await unknownUserResponse.Content.ReadAsStringAsync();
			Assert.Equal(HttpStatusCode.Unauthorized, unknownUserResponse.StatusCode);
			Assert.Equal(wrongPasswordMessage, unknownUserMessage);
		}

		[Fact]
		public async Task Login_Should_Return400_When_FieldsAreEmpty()
		{
			var response = await _client.PostAsJsonAsync(LoginRoute, new { username = "", password = "" });

			Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
		}
	}
}
