using GroupSwitch.Data.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Auth.Interfaces
{
    public interface IAuthenticationService
    {
        Task<User> AuthenticateAsync(string username, string password, CancellationToken cancellationToken);
    }
}
