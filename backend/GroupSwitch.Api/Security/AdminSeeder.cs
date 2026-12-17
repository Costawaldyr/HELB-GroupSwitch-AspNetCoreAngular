using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities.Enums;
using GroupSwitch.Data.Repositories.Interfaces;

namespace GroupSwitch.Api.Security
{
    public static class AdminSeeder
    {
		public static async Task SeedAsync(IServiceProvider services, AdminSeedSettings settings, CancellationToken cancellationToken)
		{
			using IServiceScope scope = services.CreateScope();

			IUserRepository userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
			bool adminAlreadyExists = await userRepository.ExistsByUsernameAsync(settings.Username, cancellationToken);

			if (adminAlreadyExists)
			{
				return;
			}

			IUserService userService = scope.ServiceProvider.GetRequiredService<IUserService>();
			NewAdmin newAdmin = new NewAdmin(
				settings.Username,
				settings.Email,
				settings.FirstName,
				settings.LastName,
				settings.Password);

			await userService.CreateAdminAsync(newAdmin, cancellationToken);
		}
	}
}
