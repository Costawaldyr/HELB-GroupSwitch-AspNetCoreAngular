using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Business.Users.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;

namespace GroupSwitch.Api.ErrorHandling
{
	public class BusinessExceptionHandler : IExceptionHandler
	{
		private static readonly IReadOnlyDictionary<Type, int> StatusCodesByException = new Dictionary<Type, int>
		{
			[typeof(UserNotFoundException)] = StatusCodes.Status404NotFound,
			[typeof(StudentNotFoundException)] = StatusCodes.Status404NotFound,
			[typeof(DuplicateValueException)] = StatusCodes.Status409Conflict,

			// ajoute les autres exceptions métier ici
		};

		public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
		{
			if (!StatusCodesByException.TryGetValue(exception.GetType(), out int statusCode))
			{
				return false;
			}

			httpContext.Response.StatusCode = statusCode;
			await httpContext.Response.WriteAsJsonAsync(
				new ProblemDetails { Status = statusCode, Title = exception.Message },
				cancellationToken);

			return true;
		}
	}
}