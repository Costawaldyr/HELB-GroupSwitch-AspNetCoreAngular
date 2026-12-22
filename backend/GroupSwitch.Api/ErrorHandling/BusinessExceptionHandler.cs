using GroupSwitch.Business.AI.Exceptions;
using GroupSwitch.Business.AI.Settings.Exceptions;
using GroupSwitch.Business.Assignments.Exceptions;
using GroupSwitch.Business.Categories.Exceptions;
using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Business.FileManager.Exceptions;
using GroupSwitch.Business.Requests.Exceptions;
using GroupSwitch.Business.Swaps.Exceptions;
using GroupSwitch.Business.Users.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using GroupSwitch.Business.Groups.Exceptions;

namespace GroupSwitch.Api.ErrorHandling
{
	public class BusinessExceptionHandler : IExceptionHandler
	{

		private static readonly IReadOnlyDictionary<Type, int> StatusCodesByException = new Dictionary<Type, int>
		{
			[typeof(UserNotFoundException)] = StatusCodes.Status404NotFound,
			[typeof(StudentNotFoundException)] = StatusCodes.Status404NotFound,
			[typeof(StudyBlockNotFoundException)] = StatusCodes.Status404NotFound,
			[typeof(StudentGroupNotFoundException)] = StatusCodes.Status404NotFound,

			[typeof(DuplicateValueException)] = StatusCodes.Status409Conflict,
			[typeof(UsernameAlreadyExistsException)] = StatusCodes.Status409Conflict,
			[typeof(LastAdminCannotBeDeletedException)] = StatusCodes.Status409Conflict,
			[typeof(StudyBlockNotEmptyException)] = StatusCodes.Status409Conflict,
			[typeof(StudentGroupNotEmptyException)] = StatusCodes.Status409Conflict,
			[typeof(CapacityBelowAssignmentsException)] = StatusCodes.Status409Conflict,
			[typeof(GroupWithoutStudyBlockException)] = StatusCodes.Status409Conflict,

			[typeof(VirtualCategoryNotFoundException)] = StatusCodes.Status404NotFound,
			[typeof(VirtualCategoryInUseException)] = StatusCodes.Status409Conflict,

			[typeof(InvalidCapacityException)] = StatusCodes.Status400BadRequest,

			[typeof(GroupNotInBlockException)] = StatusCodes.Status400BadRequest,
			[typeof(GroupFullException)] = StatusCodes.Status409Conflict,

			[typeof(ChangeRequestNotFoundException)] = StatusCodes.Status404NotFound,
			[typeof(AssignmentNotFoundException)] = StatusCodes.Status404NotFound,
			[typeof(PendingChangeRequestExistsException)] = StatusCodes.Status409Conflict,
			[typeof(ChangeRequestAlreadyDecidedException)] = StatusCodes.Status409Conflict,
			[typeof(ChangeRequestOutdatedException)] = StatusCodes.Status409Conflict,
			[typeof(InvalidCsvFormatException)] = StatusCodes.Status400BadRequest,
			[typeof(InvalidSwapProposalException)] = StatusCodes.Status400BadRequest,

			[typeof(AiAnalysisUnavailableException)] = StatusCodes.Status503ServiceUnavailable,
			[typeof(InvalidAiSettingsException)] = StatusCodes.Status400BadRequest,
		};

		private readonly ILogger<BusinessExceptionHandler> _logger;

		public BusinessExceptionHandler(ILogger<BusinessExceptionHandler> logger)
		{
			_logger = logger;
		}

		public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
		{
			if (!StatusCodesByException.TryGetValue(exception.GetType(), out int statusCode))
			{
				return false;
			}

			_logger.LogInformation("Business rule refused the request with status {StatusCode}: {ExceptionType}.", statusCode, exception.GetType().Name);

			httpContext.Response.StatusCode = statusCode;

			await httpContext.Response.WriteAsJsonAsync(
				new ProblemDetails 
				{
					Status = statusCode, 
					Title = exception.Message 
				},
				cancellationToken
			);

			return true;
		}

	}
}