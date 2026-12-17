using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Data.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly GroupSwitchDbContext _dbContext;

        public UserRepository(GroupSwitchDbContext context)
        {
            _dbContext = context;
        }

        public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken)
        {
            return _dbContext.Users.FirstOrDefaultAsync(user => user.Username == username, cancellationToken);
        }

        public Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken)
        {
            return _dbContext.Users.AnyAsync(user => user.Username == username, cancellationToken);
        }

        public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken)
        {
            return _dbContext.Users.AnyAsync(user => user.Email == email, cancellationToken);
        }

        public async Task AddAsync(User user, CancellationToken cancellationToken)
        {
            _dbContext.Users.Add(user);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return _dbContext.Users.FirstOrDefaultAsync(user => user.Id == id, cancellationToken);
        }
    }
}
