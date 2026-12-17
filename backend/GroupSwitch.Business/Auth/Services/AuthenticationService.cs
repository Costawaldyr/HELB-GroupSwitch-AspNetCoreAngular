using GroupSwitch.Business.Auth.Exceptions;
using GroupSwitch.Business.Auth.Interfaces;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;


namespace GroupSwitch.Business.Auth.Services
{
    public class AuthenticationService : IAuthenticationService
    {
		private static readonly string UnknownUserPasswordHash =
			new PasswordHasher<User>().HashPassword(new User(), Guid.NewGuid().ToString());

		private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher<User> _passwordHasher;

        public AuthenticationService(IUserRepository userRepository, IPasswordHasher<User> passwordHasher)
        {
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
        }

        public async Task<User> AuthenticateAsync(string username, string password, CancellationToken cancellationToken)
        {
			User? user = await _userRepository.GetByUsernameAsync(username, cancellationToken);
			string passwordHash = user?.PasswordHash ?? UnknownUserPasswordHash;
			PasswordVerificationResult verification = _passwordHasher.VerifyHashedPassword(user ?? new User(), passwordHash, password);

			if (user is null || verification == PasswordVerificationResult.Failed)
			{
				throw new InvalidCredentialsException();
			}

			return user;
		}
    }
}
