using GroupSwitch.Api.Security;
using GroupSwitch.Business.Auth.Exceptions;
using GroupSwitch.Business.Auth.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using GroupSwitch.Api.Dto.Auth;

namespace GroupSwitch.Api.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
		private readonly IAuthenticationService _authenticationService;
        private readonly JwtTokenGenerator _jwtTokenGenerator;
		private readonly ILogger<AuthController> _logger;

		public AuthController(IAuthenticationService authenticationService, JwtTokenGenerator jwtTokenGenerator, ILogger<AuthController> logger)
        {
            _authenticationService = authenticationService;
            _jwtTokenGenerator = jwtTokenGenerator;
            _logger = logger;
        }

        [HttpPost]
        [Route("login")]
        [AllowAnonymous]
		[EnableRateLimiting(Policies.Login)]
        [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType(StatusCodes.Status429TooManyRequests)]
		public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var user = await _authenticationService.AuthenticateAsync(request.Username, request.Password, cancellationToken);
                var token = _jwtTokenGenerator.GenerateToken(user);

				return Ok(new LoginResponse(token.Value, token.ExpiresAtUtc, user.Username, user.FirstName, user.LastName, user.Role.ToString()));
			}
            catch (InvalidCredentialsException)
            {
				_logger.LogWarning("Failed login attempt from {ClientAddress}.", HttpContext.Connection.RemoteIpAddress?.ToString());
				return Unauthorized(new ProblemDetails 
				{ 
					Title = InvalidCredentialsException.DefaultMessage,
					Status = StatusCodes.Status401Unauthorized 
				});
			}
        }

        [HttpGet]
        [Route("me")]
		[Authorize]
        [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public ActionResult<CurrentUserResponse> Me()
        {
			string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
			string? username = User.FindFirstValue(ClaimTypes.Name);
			string? role = User.FindFirstValue(ClaimTypes.Role);

            if (userId is null || username is null || role is null)
            {
                return Unauthorized();
            }

            return Ok(new CurrentUserResponse(userId, username, role));
        }
    }
}
