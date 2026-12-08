using GroupSwitch.Data.Entities.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Users.Models
{
    public record NewUser(
        string Username,
        string Email,
        string FirstName,
        string LastName,
        string Password,
        UserRole Role
    );
}
