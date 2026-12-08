using GroupSwitch.Api.Dto;
using GroupSwitch.Api.Security;
using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Business.Users.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace GroupSwitch.Api.Controllers
{
    [Route("api/users")]
    [ApiController]
    [Authorize(Policy = Policies.AdminOnly)]
    public class UsersController : ControllerBase
    {
        private const string GetUserByIdRouteName = "GetUserById";

        private readonly IUserService _userService;

        public UsersController(IUserService userService) 
        {
            _userService = userService;
        }


        [HttpGet]
        [Route("{id:guid}", Name = GetUserByIdRouteName)]
        [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UserResponse>> GetById(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var user = await _userService.GetByIdAsync(id, cancellationToken);
                return Ok(UserResponse.FromEntity(user));
            }
            catch (UserNotFoundException exception)
            {
                return NotFound(new ProblemDetails { Title = exception.Message });
            }
        }

        [HttpPost]
        [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<UserResponse>> Create(CreateUserRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var newUser = new NewUser(
                    request.Username,
                    request.Email,
                    request.FirstName,
                    request.LastName,
                    request.Password,
                    request.Role
				);

                var user = await _userService.CreateUserAsync(newUser, cancellationToken);
                var response = UserResponse.FromEntity(user);

                return CreatedAtRoute(GetUserByIdRouteName, new { id = user.Id }, response);
            }
            catch (UsernameAlreadyExistsException exception)
            {
                return Conflict(new ProblemDetails { Title = exception.Message });
            }
        }

    }
}
