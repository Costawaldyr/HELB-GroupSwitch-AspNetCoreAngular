using GroupSwitch.Business.AI.Exceptions;
using GroupSwitch.Business.AI.Interfaces;
using GroupSwitch.Business.AI.Models;
using GroupSwitch.Business.AI.Providers.Fake;
using GroupSwitch.Business.AI.Providers.Groq;
using GroupSwitch.Business.AI.Settings.Interfaces;
using GroupSwitch.Business.AI.Settings.Models;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;

namespace GroupSwitch.Api.Settings;

// The analyzer the application uses: it reads the settings at each call, so an admin changes provider, model or key
// from the frontend without restarting the API.
public class ConfiguredRequestAnalyzer : IRequestAnalyzer
{
	public const string GroqHttpClientName = "groq";

	private const string MissingKeyMessage = "No AI API key is configured. An administrator can set it in Settings.";

	private readonly IAiSettingsService _settingsService;
	private readonly IHttpClientFactory _httpClientFactory;
	private readonly GroqOptions _groqDefaults;
	private readonly ILoggerFactory _loggerFactory;

	public ConfiguredRequestAnalyzer(
		IAiSettingsService settingsService,
		IHttpClientFactory httpClientFactory,
		IOptions<GroqOptions> groqDefaults,
		ILoggerFactory loggerFactory)
	{
		_settingsService = settingsService;
		_httpClientFactory = httpClientFactory;
		_groqDefaults = groqDefaults.Value;
		_loggerFactory = loggerFactory;
	}

	public async Task<RequestAnalysis> AnalyzeAsync(string requestText, CancellationToken cancellationToken)
	{
		EffectiveAiSettings settings = await _settingsService.GetAsync(cancellationToken);

		if (settings.Provider == AiProviderKind.Fake)
		{
			return await new FakeRequestAnalyzer().AnalyzeAsync(requestText, cancellationToken);
		}

		GroqOptions options = BuildGroqOptions(settings);
		IRequestAnalyzer groqAnalyzer = new GroqRequestAnalyzer(CreateGroqClient(options), Options.Create(options), _loggerFactory.CreateLogger<GroqRequestAnalyzer>());

		return await groqAnalyzer.AnalyzeAsync(requestText, cancellationToken);
	}

	private GroqOptions BuildGroqOptions(EffectiveAiSettings settings)
	{
		if (string.IsNullOrEmpty(settings.ApiKey))
		{
			throw new AiAnalysisUnavailableException(MissingKeyMessage);
		}

		GroqOptions options = new()
		{
			ApiKey = settings.ApiKey,
			Model = settings.Model,
			BaseUrl = _groqDefaults.BaseUrl,
			TimeoutSeconds = _groqDefaults.TimeoutSeconds,
		};

		if (!new GroqOptionsValidator().Validate(null, options).Succeeded)
		{
			throw new AiAnalysisUnavailableException(MissingKeyMessage);
		}

		return options;
	}

	private HttpClient CreateGroqClient(GroqOptions options)
	{
		HttpClient client = _httpClientFactory.CreateClient(GroqHttpClientName);
		client.BaseAddress = new Uri(options.BaseUrl);
		client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
		client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);

		return client;
	}
}
