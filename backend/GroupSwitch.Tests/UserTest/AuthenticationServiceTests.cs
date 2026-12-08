using GroupSwitch.Business.Auth.Exceptions;
using GroupSwitch.Business.Auth.Services;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Entities.Enums;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Tests.UserTest
{
	public class AuthenticationServiceTests
	{
		private const string Username = "student1";
		private const string Password = "Password123!";
		private const string WrongPassword = "WrongPassword!";
		private const string UnknownUsername = "unknown";

		private readonly AuthenticationService _authenticationService;

		public AuthenticationServiceTests()
		{
			var passwordHasher = new PasswordHasher<User>();
			var user = new User { Username = Username, Role = UserRole.Student };
			user.PasswordHash = passwordHasher.HashPassword(user, Password);

			var userRepository = new FakeUserRepository();
			userRepository.Add(user);

			_authenticationService = new AuthenticationService(userRepository, passwordHasher);
		}

		[Fact]
		public async Task AuthenticateAsync_Should_ReturnUser_When_CredentialsAreValid()
		{
			var user = await _authenticationService.AuthenticateAsync(Username, Password, CancellationToken.None);

			Assert.Equal(Username, user.Username);
		}

		[Fact]
		public async Task AuthenticateAsync_Should_ThrowInvalidCredentials_When_PasswordIsWrong()
		{
			await Assert.ThrowsAsync<InvalidCredentialsException>(
				() => _authenticationService.AuthenticateAsync(Username, WrongPassword, CancellationToken.None));
		}

		[Fact]
		public async Task AuthenticateAsync_Should_ThrowInvalidCredentials_When_UserDoesNotExist()
		{
			await Assert.ThrowsAsync<InvalidCredentialsException>(
				() => _authenticationService.AuthenticateAsync(UnknownUsername, Password, CancellationToken.None));
		}
	}
}
