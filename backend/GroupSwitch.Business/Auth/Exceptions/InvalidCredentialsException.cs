using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Auth.Exceptions
{
    public class InvalidCredentialsException : Exception
    {
        private const string DefaultMessage = "Invalid username or password.";

        public InvalidCredentialsException() : base(DefaultMessage)
        {
        }
    }
}
