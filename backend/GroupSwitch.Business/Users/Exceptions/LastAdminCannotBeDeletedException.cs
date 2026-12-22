using System;

namespace GroupSwitch.Business.Users.Exceptions
{
	public class LastAdminCannotBeDeletedException : Exception
	{
		public LastAdminCannotBeDeletedException() : base("The last remaining admin account cannot be deleted.")
		{
		}
	}
}
