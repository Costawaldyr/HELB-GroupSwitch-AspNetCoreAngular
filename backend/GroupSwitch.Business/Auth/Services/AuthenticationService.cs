using GroupSwitch.Business.Auth.Exceptions;
using GroupSwitch.Business.Auth.Interfaces;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Auth.Services
{
    public class AuthenticationService : IAuthenticationService
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher<User> _passwordHasher;

        public AuthenticationService(IUserRepository userRepository, IPasswordHasher<User> passwordHasher)
        {
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
        }

        public async Task<User> AuthenticateAsync(string username, string password, CancellationToken cancellationToken)
        {
            var user = await _userRepository.GetByUsernameAsync(username, cancellationToken);

            if (user is null)
            {
                throw new InvalidCredentialsException();
            }

            var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);

            if (verification == PasswordVerificationResult.Failed)
            {
                throw new InvalidCredentialsException();
            }

            return user;
        }
    }
}
