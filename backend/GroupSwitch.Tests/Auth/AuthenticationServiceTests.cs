using GroupSwitch.Business.Auth.Exceptions;
using GroupSwitch.Business.Auth.Services;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories;
using GroupSwitch.Data.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using Moq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace GroupSwitch.Tests.Auth
{
	public class AuthenticationServiceTests
	{
		private const string ValidUsername = "admin";
		private const string ValidPassword = "Password123!";
		private const string WrongPassword = "WrongPassword!";
		private const string StoredPasswordHash = "stored-password-hash";

		private readonly Mock<IUserRepository> _userRepositoryMock = new Mock<IUserRepository>();
		private readonly Mock<IPasswordHasher<User>> _passwordHasherMock = new Mock<IPasswordHasher<User>>();
		private readonly AuthenticationService _authenticationService;

		public AuthenticationServiceTests()
		{
			_authenticationService = new AuthenticationService(_userRepositoryMock.Object, _passwordHasherMock.Object);
		}

		[Fact]
		public async Task AuthenticateAsync_Should_ReturnUser_When_PasswordIsValid()
		{
			User storedUser = CreateStoredUser();
			SetupUserFound(storedUser);
			SetupPasswordResult(storedUser, ValidPassword, PasswordVerificationResult.Success);

			User authenticatedUser = await _authenticationService.AuthenticateAsync(ValidUsername, ValidPassword, CancellationToken.None);

			Assert.Same(storedUser, authenticatedUser);
		}

		[Fact]
		public async Task AuthenticateAsync_Should_ThrowInvalidCredentials_When_PasswordIsWrong()
		{
			User storedUser = CreateStoredUser();
			SetupUserFound(storedUser);
			SetupPasswordResult(storedUser, WrongPassword, PasswordVerificationResult.Failed);

			await Assert.ThrowsAsync<InvalidCredentialsException>(
				() => _authenticationService.AuthenticateAsync(ValidUsername, WrongPassword, CancellationToken.None));
		}

		[Fact]
		public async Task AuthenticateAsync_Should_ThrowInvalidCredentials_When_UserDoesNotExist()
		{
			SetupUserMissing();
			SetupAnyPasswordFails();

			await Assert.ThrowsAsync<InvalidCredentialsException>(
				() => _authenticationService.AuthenticateAsync(ValidUsername, ValidPassword, CancellationToken.None));
		}

		[Fact]
		public async Task AuthenticateAsync_Should_VerifyPassword_When_UserDoesNotExist()
		{
			SetupUserMissing();
			SetupAnyPasswordFails();

			await Assert.ThrowsAsync<InvalidCredentialsException>(
				() => _authenticationService.AuthenticateAsync(ValidUsername, ValidPassword, CancellationToken.None));

			_passwordHasherMock.Verify(
				hasher => hasher.VerifyHashedPassword(It.IsAny<User>(), It.IsAny<string>(), ValidPassword),
				Times.Once);
		}

		private static User CreateStoredUser()
		{
			return new User
			{
				Username = ValidUsername,
				PasswordHash = StoredPasswordHash
			};
		}

		private void SetupUserFound(User storedUser)
		{
			_userRepositoryMock
				.Setup(repository => repository.GetByUsernameAsync(ValidUsername, It.IsAny<CancellationToken>()))
				.ReturnsAsync(storedUser);
		}

		private void SetupUserMissing()
		{
			_userRepositoryMock
				.Setup(repository => repository.GetByUsernameAsync(ValidUsername, It.IsAny<CancellationToken>()))
				.ReturnsAsync((User?)null);
		}

		private void SetupPasswordResult(User storedUser, string providedPassword, PasswordVerificationResult result)
		{
			_passwordHasherMock
				.Setup(hasher => hasher.VerifyHashedPassword(storedUser, StoredPasswordHash, providedPassword))
				.Returns(result);
		}

		private void SetupAnyPasswordFails()
		{
			_passwordHasherMock
				.Setup(hasher => hasher.VerifyHashedPassword(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()))
				.Returns(PasswordVerificationResult.Failed);
		}
	}
}