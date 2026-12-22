using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Business.Common.Guards;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace GroupSwitch.Tests.Common
{
	public class UniqueValueGuardTests
	{
		private const string UsernameFieldName = "Username";
		private const string TakenUsername = "admin";

		[Fact]
		public async Task EnsureAllAreFreeAsync_Should_ThrowDuplicateValue_When_ValueIsAlreadyUsed()
		{
			UniqueCheck takenUsernameCheck = new UniqueCheck(
				UsernameFieldName,
				TakenUsername,
				(string value, CancellationToken token) => Task.FromResult(true));
			List<UniqueCheck> checks = new List<UniqueCheck> { takenUsernameCheck };

			await Assert.ThrowsAsync<DuplicateValueException>(
				() => UniqueValueGuard.EnsureAllAreFreeAsync(checks, CancellationToken.None));
		}

		[Fact]
		public async Task EnsureAllAreFreeAsync_Should_NotThrow_When_AllValuesAreFree()
		{
			UniqueCheck freeUsernameCheck = new UniqueCheck(
				UsernameFieldName,
				TakenUsername,
				(string value, CancellationToken token) => Task.FromResult(false));
			List<UniqueCheck> checks = new List<UniqueCheck> { freeUsernameCheck };

			System.Exception? exception = await Record.ExceptionAsync(
				() => UniqueValueGuard.EnsureAllAreFreeAsync(checks, CancellationToken.None));

			Assert.Null(exception);
		}
	}
}