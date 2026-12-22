using GroupSwitch.Api.Security;
using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using GroupSwitch.Api.Dto.Auth;

namespace GroupSwitch.Api.Controllers
{
	[ApiController]
	[Route("api/admins")]
	[Authorize(Policy = Policies.AdminOnly)]
	public class AdminsController : ControllerBase
	{
		private const string GetAdminByIdRouteName = "GetAdminById";

		private readonly IUserService _userService;
		private readonly ILogger<AdminsController> _logger;

		public AdminsController(IUserService userService, ILogger<AdminsController> logger)
		{
			_userService = userService;
			_logger = logger;
		}

		[HttpGet]
		[Route("{id:guid}", Name = GetAdminByIdRouteName)]
		[ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		public async Task<ActionResult<UserResponse>> GetById(Guid id, CancellationToken cancellationToken)
		{
			try
			{
				User admin = await _userService.GetByIdAsync(id, cancellationToken);
				return Ok(UserResponse.FromEntity(admin));
			}
			catch (UserNotFoundException exception)
			{
				return NotFound(new ProblemDetails 
				{
					Title = exception.Message
				});
			}
		}

		[HttpPost]
		[ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
		[ProducesResponseType(StatusCodes.Status400BadRequest)]
		[ProducesResponseType(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<UserResponse>> Create(CreateAdminRequest request, CancellationToken cancellationToken)
		{
			string currentAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

			try
			{

				NewAdmin newAdmin = new NewAdmin(
					request.Username,
					request.Email,
					request.FirstName,
					request.LastName,
					request.Password
				);

				User admin = await _userService.CreateAdminAsync(newAdmin, cancellationToken);
				_logger.LogInformation("Admin {NewAdminId} created by admin {CurrentAdminId}.", admin.Id, currentAdminId);

				return CreatedAtRoute(
					GetAdminByIdRouteName, 
					new { id = admin.Id }, 
					UserResponse.FromEntity(admin)
				);
			}
			catch (DuplicateValueException exception)
			{
				_logger.LogWarning("Admin creation refused for admin {CurrentAdminId}: duplicate value.", currentAdminId);

				return Conflict(new ProblemDetails
				{
					Title = exception.Message
				});
			}
		}

		// Self-service only: an admin manages their own account, never another admin's, so the id
		// always comes from the JWT, never from the URL.
		[HttpPut]
		[Route("me")]
		[ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType(StatusCodes.Status400BadRequest)]
		[ProducesResponseType(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<UserResponse>> UpdateMe(UpdateAdminRequest request, CancellationToken cancellationToken)
		{
			Guid currentAdminId = CurrentAdminId();

			try
			{
				AdminUpdate update = new AdminUpdate(request.Email, request.FirstName, request.LastName);
				User admin = await _userService.UpdateAdminAsync(currentAdminId, update, cancellationToken);
				return Ok(UserResponse.FromEntity(admin));
			}
			catch (DuplicateValueException exception)
			{
				return Conflict(new ProblemDetails
				{
					Title = exception.Message
				});
			}
		}

		[HttpDelete]
		[Route("me")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType(StatusCodes.Status409Conflict)]
		public async Task<IActionResult> DeleteMe(CancellationToken cancellationToken)
		{
			Guid currentAdminId = CurrentAdminId();

			await _userService.DeleteAdminAsync(currentAdminId, cancellationToken);
			_logger.LogInformation("Admin {CurrentAdminId} deleted their own account.", currentAdminId);

			return NoContent();
		}

		private Guid CurrentAdminId()
		{
			return Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
		}
	}
}