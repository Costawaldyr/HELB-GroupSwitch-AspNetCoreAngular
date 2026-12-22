using GroupSwitch.Api.ErrorHandling;
using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Business.Users.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using GroupSwitch.Business.Groups.Exceptions;

namespace GroupSwitch.Tests.Errors
{
	public class BusinessExceptionHandlerTests
	{
		private const int MissingStudentId = 42;
		private const int NonEmptyStudyBlockId = 7;
		private const string UnknownErrorMessage = "Internal detail that must never reach the client.";

		private readonly BusinessExceptionHandler _businessExceptionHandler =
			new BusinessExceptionHandler(NullLogger<BusinessExceptionHandler>.Instance);

		[Fact]
		public async Task TryHandleAsync_Should_Return404_When_StudentDoesNotExist()
		{
			DefaultHttpContext httpContext = new DefaultHttpContext();

			bool handled = await _businessExceptionHandler.TryHandleAsync(
				httpContext,
				new StudentNotFoundException(MissingStudentId),
				CancellationToken.None);

			Assert.True(handled);
			Assert.Equal((int)HttpStatusCode.NotFound, httpContext.Response.StatusCode);
		}

		[Fact]
		public async Task TryHandleAsync_Should_Return409_When_StudyBlockIsNotEmpty()
		{
			DefaultHttpContext httpContext = new DefaultHttpContext();

			bool handled = await _businessExceptionHandler.TryHandleAsync(
				httpContext,
				new StudyBlockNotEmptyException(NonEmptyStudyBlockId),
				CancellationToken.None);

			Assert.True(handled);
			Assert.Equal((int)HttpStatusCode.Conflict, httpContext.Response.StatusCode);
		}

		[Fact]
		public async Task TryHandleAsync_Should_ReturnFalse_When_ExceptionIsUnknown()
		{
			DefaultHttpContext httpContext = new DefaultHttpContext();

			bool handled = await _businessExceptionHandler.TryHandleAsync(
				httpContext,
				new InvalidOperationException(UnknownErrorMessage),
				CancellationToken.None);

			Assert.False(handled);
			Assert.Equal((int)HttpStatusCode.OK, httpContext.Response.StatusCode);
		}
	}
}