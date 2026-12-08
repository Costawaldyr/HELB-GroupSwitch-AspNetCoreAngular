using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Business.Users.Models;
using GroupSwitch.Business.Users.Services;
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
	public class UserServiceTests
	{
		private const string Username = "new-student";
		private const string Password = "Password123!";

		private readonly FakeUserRepository _userRepository = new();
		private readonly PasswordHasher<User> _passwordHasher = new();
		private readonly UserService _userService;

		public UserServiceTests()
		{
			_userService = new UserService(_userRepository, _passwordHasher);
		}

		[Fact]
		public async Task CreateUserAsync_Should_StoreHashedPassword_When_UserIsCreated()
		{
			var user = await _userService.CreateUserAsync(CreateNewUser(Username), CancellationToken.None);

			var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, Password);
			Assert.NotEqual(Password, user.PasswordHash);
			Assert.Equal(PasswordVerificationResult.Success, verification);
		}

		[Fact]
		public async Task CreateUserAsync_Should_SaveUser_When_UsernameIsFree()
		{
			await _userService.CreateUserAsync(CreateNewUser(Username), CancellationToken.None);

			Assert.Single(_userRepository.Users);
		}

		[Fact]
		public async Task CreateUserAsync_Should_ThrowUsernameAlreadyExists_When_UsernameIsTaken()
		{
			await _userService.CreateUserAsync(CreateNewUser(Username), CancellationToken.None);

			await Assert.ThrowsAsync<UsernameAlreadyExistsException>(
				() => _userService.CreateUserAsync(CreateNewUser(Username), CancellationToken.None));
		}

		[Fact]
		public async Task GetByIdAsync_Should_ThrowUserNotFound_When_IdIsUnknown()
		{
			await Assert.ThrowsAsync<UserNotFoundException>(
				() => _userService.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));
		}

		private static NewUser CreateNewUser(string username)
		{
			return new NewUser(username, $"{username}@test.local", "Test", "User", Password, UserRole.Student);
		}
	}
}
