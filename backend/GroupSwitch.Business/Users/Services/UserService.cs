using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Entities.Enums;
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
		private const string UsernameField = "username";
		private const string EmailField = "email";

		private readonly IUserRepository _userRepository;
		private readonly IPasswordHasher<User> _passwordHasher;

		public UserService(IUserRepository userRepository, IPasswordHasher<User> passwordHasher)
		{
			_userRepository = userRepository;
			_passwordHasher = passwordHasher;
		}

		public async Task<User> CreateAdminAsync(NewAdmin newAdmin, CancellationToken cancellationToken)
		{
			await EnsureIsFreeAsync(UsernameField, newAdmin.Username, _userRepository.ExistsByUsernameAsync, cancellationToken);
			await EnsureIsFreeAsync(EmailField, newAdmin.Email, _userRepository.ExistsByEmailAsync, cancellationToken);

			User admin = new User
			{
				Username = newAdmin.Username,
				Email = newAdmin.Email,
				FirstName = newAdmin.FirstName,
				LastName = newAdmin.LastName,
				Role = UserRole.Admin
			};
			admin.PasswordHash = _passwordHasher.HashPassword(admin, newAdmin.Password);

			await _userRepository.AddAsync(admin, cancellationToken);
			return admin;
		}

		public async Task<User> GetByIdAsync(Guid id, CancellationToken cancellationToken)
		{
			User? user = await _userRepository.GetByIdAsync(id, cancellationToken);
			if (user is null)
			{
				throw new UserNotFoundException(id);
			}

			return user;
		}

		private static async Task EnsureIsFreeAsync(string fieldName, string value, Func<string, CancellationToken, Task<bool>> existsAsync, CancellationToken cancellationToken)
		{
			bool isAlreadyUsed = await existsAsync(value, cancellationToken);
			if (isAlreadyUsed)
			{
				throw new DuplicateValueException(fieldName, value);
			}
		}
	}
}
