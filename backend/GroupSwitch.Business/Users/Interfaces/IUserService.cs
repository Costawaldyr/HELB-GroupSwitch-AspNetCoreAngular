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
		Task<User> CreateAdminAsync(NewAdmin newAdmin, CancellationToken cancellationToken);
		Task<User> GetByIdAsync(Guid id, CancellationToken cancellationToken);
		Task<User> UpdateAdminAsync(Guid id, AdminUpdate update, CancellationToken cancellationToken);
		Task DeleteAdminAsync(Guid id, CancellationToken cancellationToken);
	}
}
