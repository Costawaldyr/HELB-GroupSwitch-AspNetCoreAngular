using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Tests.UserTest
{
	public class FakeUserRepository : IUserRepository
	{
		private readonly List<User> _users = new();

		public IReadOnlyList<User> Users => _users;

		public void Add(User user)
		{
			_users.Add(user);
		}

		public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken)
		{
			return Task.FromResult(_users.FirstOrDefault(user => user.Username == username));
		}

		public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
		{
			return Task.FromResult(_users.FirstOrDefault(user => user.Id == id));
		}

		public Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken)
		{
			return Task.FromResult(_users.Any(user => user.Username == username));
		}

		public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken)
		{
			return Task.FromResult(_users.Any(user => user.Email == email));
		}

		public Task AddAsync(User user, CancellationToken cancellationToken)
		{
			_users.Add(user);
			return Task.CompletedTask;
		}
	}
}
