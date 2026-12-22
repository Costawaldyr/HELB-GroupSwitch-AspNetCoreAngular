using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Business.Common.Guards;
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
			string username = newAdmin.Username.Trim();
			string email = newAdmin.Email.Trim().ToLowerInvariant();

			await UniqueValueGuard.EnsureAllAreFreeAsync(
				[
					new UniqueCheck(UsernameField, username, _userRepository.ExistsByUsernameAsync),
					new UniqueCheck(EmailField, email, _userRepository.ExistsByEmailAsync)
				],
				cancellationToken);

			User admin = new User
			{
				Username = username,
				Email = email,
				FirstName = newAdmin.FirstName.Trim(),
				LastName = newAdmin.LastName.Trim(),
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

		public async Task<User> UpdateAdminAsync(Guid id, AdminUpdate update, CancellationToken cancellationToken)
		{
			User admin = await GetByIdAsync(id, cancellationToken);
			string email = update.Email.Trim().ToLowerInvariant();

			if (!string.Equals(admin.Email, email, StringComparison.OrdinalIgnoreCase))
			{
				await UniqueValueGuard.EnsureAllAreFreeAsync(
					[new UniqueCheck(EmailField, email, _userRepository.ExistsByEmailAsync)],
					cancellationToken);
			}

			admin.Email = email;
			admin.FirstName = update.FirstName.Trim();
			admin.LastName = update.LastName.Trim();

			await _userRepository.SaveChangesAsync(cancellationToken);
			return admin;
		}

		public async Task DeleteAdminAsync(Guid id, CancellationToken cancellationToken)
		{
			User admin = await GetByIdAsync(id, cancellationToken);

			int adminCount = await _userRepository.CountByRoleAsync(UserRole.Admin, cancellationToken);
			if (adminCount <= 1)
			{
				throw new LastAdminCannotBeDeletedException();
			}

			await _userRepository.DeleteAsync(admin, cancellationToken);
		}
	}
}
