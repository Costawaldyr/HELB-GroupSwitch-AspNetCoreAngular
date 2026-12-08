using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Users.Interfaces
{
    public interface IUserService
    {
        Task<User> CreateUserAsync(NewUser newUser, CancellationToken cancellationToken);
        Task<User> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    }
}
