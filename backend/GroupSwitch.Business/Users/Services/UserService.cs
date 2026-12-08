using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Users.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher<User> _passwordHasher;

        public UserService(IUserRepository userRepository, IPasswordHasher<User> passwordHasher)
        {
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
        }

        public async Task<User> CreateUserAsync(NewUser newUser, CancellationToken cancellationToken)
        {
            var isUsernameTaken = await _userRepository.ExistsByUsernameAsync(newUser.Username, cancellationToken);
            if (isUsernameTaken)
            {
                throw new UsernameAlreadyExistsException(newUser.Username);
            }

            var user = new User
            {
                Username = newUser.Username,
                Email = newUser.Email,
                FirstName = newUser.FirstName,
                LastName = newUser.LastName,
                Role = newUser.Role
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, newUser.Password);

            await _userRepository.AddAsync(user, cancellationToken);
            return user;
        }


        public async Task<User> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            var user = await _userRepository.GetByIdAsync(id, cancellationToken);
            if (user is null)
            {
                throw new UserNotFoundException(id);
            }

            return user;
        }
    }
}
