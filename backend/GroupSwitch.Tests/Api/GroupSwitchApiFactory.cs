using GroupSwitch.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GroupSwitch.Tests.Api
{
	public class GroupSwitchApiFactory : WebApplicationFactory<Program>
	{
		public const string TestEnvironment = "Testing";
		public const string TestJwtKey = "test-signing-key-used-only-by-automated-tests-0123456789";

		private readonly string _databaseName = $"GroupSwitchTests-{Guid.NewGuid()}";

		protected override void ConfigureWebHost(IWebHostBuilder builder)
		{
			builder.UseEnvironment(TestEnvironment);
			builder.UseSetting("Jwt:Key", TestJwtKey);

			builder.ConfigureTestServices(services =>
			{
				var sqlServerOptions = services.Single(
					descriptor => descriptor.ServiceType == typeof(DbContextOptions<GroupSwitchDbContext>));
				services.Remove(sqlServerOptions);

				services.AddDbContext<GroupSwitchDbContext>(options => options.UseInMemoryDatabase(_databaseName));
			});
			
		}
	}
}