using GroupSwitch.Api.Dto;
using GroupSwitch.Api.Security;
using GroupSwitch.Business.Auth.Exceptions;
using GroupSwitch.Business.Auth.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GroupSwitch.Api.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthenticationService _authenticationService;
        private readonly JwtTokenGenerator _jwtTokenGenerator;

        public AuthController(IAuthenticationService authenticationService, JwtTokenGenerator jwtTokenGenerator)
        {
            _authenticationService = authenticationService;
            _jwtTokenGenerator = jwtTokenGenerator;
        }

        [HttpPost]
        [Route("login")]
        [AllowAnonymous]
        [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var user = await _authenticationService.AuthenticateAsync(request.Username, request.Password, cancellationToken);
                var token = _jwtTokenGenerator.GenerateToken(user);

				return Ok(new LoginResponse(token.Value, token.ExpiresAtUtc, user.Username, user.FirstName, user.LastName, user.Role.ToString()));
			}
            catch (InvalidCredentialsException exception)
            {
                return Unauthorized(new ProblemDetails { Title = exception.Message });
            }
        }

        [HttpGet]
        [Route("me")]
        [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public ActionResult<CurrentUserResponse> Me()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var username = User.FindFirstValue(ClaimTypes.Name);
            var role = User.FindFirstValue(ClaimTypes.Role);

            if (userId is null || username is null || role is null)
            {
                return Unauthorized();
            }

            return Ok(new CurrentUserResponse(userId, username, role));
        }
    }
}
