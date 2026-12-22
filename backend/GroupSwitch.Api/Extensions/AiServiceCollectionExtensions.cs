using GroupSwitch.Api.Settings;
using GroupSwitch.Business.AI;
using GroupSwitch.Business.AI.Interfaces;
using GroupSwitch.Business.AI.Providers.Groq;
using GroupSwitch.Business.AI.Services;
using GroupSwitch.Business.AI.Settings.Interfaces;
using GroupSwitch.Business.AI.Settings.Services;
using Microsoft.AspNetCore.DataProtection;

namespace GroupSwitch.Api.Extensions;

// Registers the AI feature. The provider is not fixed at startup: ConfiguredRequestAnalyzer reads the settings
// (saved by an admin, otherwise appsettings / user-secrets) at each call. Ai:Mode = "Fake" (default) or "Groq".
public static class AiServiceCollectionExtensions
{
	private const string DataProtectionApplicationName = "GroupSwitch";

	public static IServiceCollection AddRequestAnalysis(this IServiceCollection services, IConfiguration configuration)
	{
		services.Configure<AiOptions>(configuration.GetSection(AiOptions.SectionName));
		services.Configure<GroqOptions>(configuration.GetSection(GroqOptions.SectionName));

		services.AddDataProtection().SetApplicationName(DataProtectionApplicationName);
		services.AddHttpClient(ConfiguredRequestAnalyzer.GroqHttpClientName);

		services.AddSingleton<IAiSettingsStore, EncryptedFileAiSettingsStore>();
		services.AddScoped<IAiSettingsService, AiSettingsService>();
		services.AddScoped<IRequestAnalyzer, ConfiguredRequestAnalyzer>();
		services.AddScoped<IRequestAnalysisService, RequestAnalysisService>();

		return services;
	}
}
