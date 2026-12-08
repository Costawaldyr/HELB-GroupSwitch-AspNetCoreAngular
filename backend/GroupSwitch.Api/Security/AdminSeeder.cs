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
            using var scope = services.CreateScope();

            var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
            var isAdminAlreadyCreated = await userRepository.ExistsByUsernameAsync(settings.Username, cancellationToken);

            if (isAdminAlreadyCreated)
            {
                return;
            }

            var userService = scope.ServiceProvider.GetRequiredService<IUserService>();
            var admin = new NewUser(
                settings.Username,
                settings.Email,
                settings.FirstName,
                settings.LastName,
                settings.Password,
                UserRole.Admin
            );

            await userService.CreateUserAsync(admin, cancellationToken);
        }
    }
}
