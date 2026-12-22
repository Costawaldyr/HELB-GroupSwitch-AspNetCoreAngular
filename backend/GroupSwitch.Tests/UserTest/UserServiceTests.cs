using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Business.Users.Models;
using GroupSwitch.Business.Users.Services;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Entities.Enums;
using GroupSwitch.Data.Repositories;
using GroupSwitch.Data.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using Moq;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace GroupSwitch.Tests.Unit.Users
{
	public class UserServiceTests
	{
		private const string NewUsername = "new-admin";
		private const string TakenUsername = "existing-admin";
		private const string TakenEmail = "taken@test.local";
		private const string NewEmail = "new@test.local";
		private const string FirstName = "Test";
		private const string LastName = "Admin";
		private const string PlainPassword = "Password123!";

		private readonly Mock<IUserRepository> _userRepositoryMock = new Mock<IUserRepository>();
		private readonly PasswordHasher<User> _passwordHasher = new PasswordHasher<User>();
		private readonly UserService _userService;

		public UserServiceTests()
		{
			_userService = new UserService(_userRepositoryMock.Object, _passwordHasher);
		}

		[Fact]
		public async Task CreateAdminAsync_Should_AddUser_When_DataIsValid()
		{
			SetupUsernameFree(NewUsername);
			SetupEmailFree(NewEmail);
			NewAdmin newAdmin = CreateNewAdmin(NewUsername, NewEmail);

			await _userService.CreateAdminAsync(newAdmin, CancellationToken.None);

			_userRepositoryMock.Verify(
				repository => repository.AddAsync(
					It.Is<User>(user => user.Username == NewUsername && user.Email == NewEmail),
					It.IsAny<CancellationToken>()),
				Times.Once);
		}

		[Fact]
		public async Task CreateAdminAsync_Should_HashPassword_When_DataIsValid()
		{
			SetupUsernameFree(NewUsername);
			SetupEmailFree(NewEmail);
			NewAdmin newAdmin = CreateNewAdmin(NewUsername, NewEmail);
			User? savedUser = null;
			_userRepositoryMock
				.Setup(repository => repository.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
				.Callback<User, CancellationToken>((user, token) => savedUser = user)
				.Returns(Task.CompletedTask);

			await _userService.CreateAdminAsync(newAdmin, CancellationToken.None);

			Assert.NotNull(savedUser);
			Assert.NotEqual(PlainPassword, savedUser!.PasswordHash);
			Assert.Equal(
				PasswordVerificationResult.Success,
				_passwordHasher.VerifyHashedPassword(savedUser, savedUser.PasswordHash, PlainPassword));
		}

		[Fact]
		public async Task CreateAdminAsync_Should_ThrowDuplicateValue_When_UsernameIsTaken()
		{
			SetupUsernameTaken(TakenUsername);
			SetupEmailFree(NewEmail);
			NewAdmin newAdmin = CreateNewAdmin(TakenUsername, NewEmail);

			await Assert.ThrowsAsync<DuplicateValueException>(
				() => _userService.CreateAdminAsync(newAdmin, CancellationToken.None));
		}

		[Fact]
		public async Task CreateAdminAsync_Should_ThrowDuplicateValue_When_EmailIsTaken()
		{
			SetupUsernameFree(NewUsername);
			SetupEmailTaken(TakenEmail);
			NewAdmin newAdmin = CreateNewAdmin(NewUsername, TakenEmail);

			await Assert.ThrowsAsync<DuplicateValueException>(
				() => _userService.CreateAdminAsync(newAdmin, CancellationToken.None));
		}

		[Fact]
		public async Task CreateAdminAsync_Should_NotSaveUser_When_UsernameIsTaken()
		{
			SetupUsernameTaken(TakenUsername);
			SetupEmailFree(NewEmail);
			NewAdmin newAdmin = CreateNewAdmin(TakenUsername, NewEmail);

			await Assert.ThrowsAsync<DuplicateValueException>(
				() => _userService.CreateAdminAsync(newAdmin, CancellationToken.None));

			_userRepositoryMock.Verify(
				repository => repository.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()),
				Times.Never);
		}

		[Fact]
		public async Task GetByIdAsync_Should_ThrowUserNotFound_When_UserDoesNotExist()
		{
			Guid missingUserId = Guid.NewGuid();
			_userRepositoryMock
				.Setup(repository => repository.GetByIdAsync(missingUserId, It.IsAny<CancellationToken>()))
				.ReturnsAsync((User?)null);

			await Assert.ThrowsAsync<UserNotFoundException>(
				() => _userService.GetByIdAsync(missingUserId, CancellationToken.None));
		}

		[Fact]
		public async Task UpdateAdminAsync_Should_SaveNewValues_When_EmailIsUnchanged()
		{
			User admin = new User { Id = Guid.NewGuid(), Email = TakenEmail, FirstName = "Old", LastName = "Name", Role = UserRole.Admin };
			_userRepositoryMock.Setup(repository => repository.GetByIdAsync(admin.Id, It.IsAny<CancellationToken>())).ReturnsAsync(admin);

			AdminUpdate update = new AdminUpdate(TakenEmail, FirstName, LastName);
			User result = await _userService.UpdateAdminAsync(admin.Id, update, CancellationToken.None);

			Assert.Equal(FirstName, result.FirstName);
			Assert.Equal(LastName, result.LastName);
			_userRepositoryMock.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
		}

		[Fact]
		public async Task UpdateAdminAsync_Should_ThrowDuplicateValue_When_NewEmailIsTaken()
		{
			User admin = new User { Id = Guid.NewGuid(), Email = NewEmail, FirstName = "Old", LastName = "Name", Role = UserRole.Admin };
			_userRepositoryMock.Setup(repository => repository.GetByIdAsync(admin.Id, It.IsAny<CancellationToken>())).ReturnsAsync(admin);
			SetupEmailTaken(TakenEmail);

			AdminUpdate update = new AdminUpdate(TakenEmail, FirstName, LastName);

			await Assert.ThrowsAsync<DuplicateValueException>(
				() => _userService.UpdateAdminAsync(admin.Id, update, CancellationToken.None));
		}

		[Fact]
		public async Task DeleteAdminAsync_Should_Delete_When_MoreThanOneAdminExists()
		{
			User admin = new User { Id = Guid.NewGuid(), Role = UserRole.Admin };
			_userRepositoryMock.Setup(repository => repository.GetByIdAsync(admin.Id, It.IsAny<CancellationToken>())).ReturnsAsync(admin);
			_userRepositoryMock.Setup(repository => repository.CountByRoleAsync(UserRole.Admin, It.IsAny<CancellationToken>())).ReturnsAsync(2);

			await _userService.DeleteAdminAsync(admin.Id, CancellationToken.None);

			_userRepositoryMock.Verify(repository => repository.DeleteAsync(admin, It.IsAny<CancellationToken>()), Times.Once);
		}

		[Fact]
		public async Task DeleteAdminAsync_Should_ThrowLastAdminCannotBeDeleted_When_OnlyOneAdminExists()
		{
			User admin = new User { Id = Guid.NewGuid(), Role = UserRole.Admin };
			_userRepositoryMock.Setup(repository => repository.GetByIdAsync(admin.Id, It.IsAny<CancellationToken>())).ReturnsAsync(admin);
			_userRepositoryMock.Setup(repository => repository.CountByRoleAsync(UserRole.Admin, It.IsAny<CancellationToken>())).ReturnsAsync(1);

			await Assert.ThrowsAsync<LastAdminCannotBeDeletedException>(
				() => _userService.DeleteAdminAsync(admin.Id, CancellationToken.None));

			_userRepositoryMock.Verify(repository => repository.DeleteAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
		}

		private static NewAdmin CreateNewAdmin(string username, string email)
		{
			return new NewAdmin(username, email, FirstName, LastName, PlainPassword);
		}

		private void SetupUsernameFree(string username)
		{
			_userRepositoryMock
				.Setup(repository => repository.ExistsByUsernameAsync(username, It.IsAny<CancellationToken>()))
				.ReturnsAsync(false);
		}

		private void SetupUsernameTaken(string username)
		{
			_userRepositoryMock
				.Setup(repository => repository.ExistsByUsernameAsync(username, It.IsAny<CancellationToken>()))
				.ReturnsAsync(true);
		}

		private void SetupEmailFree(string email)
		{
			_userRepositoryMock
				.Setup(repository => repository.ExistsByEmailAsync(email, It.IsAny<CancellationToken>()))
				.ReturnsAsync(false);
		}

		private void SetupEmailTaken(string email)
		{
			_userRepositoryMock
				.Setup(repository => repository.ExistsByEmailAsync(email, It.IsAny<CancellationToken>()))
				.ReturnsAsync(true);
		}
	}
}