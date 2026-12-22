using GroupSwitch.Business.AI.Providers.Groq;
using GroupSwitch.Business.AI.Settings.Exceptions;
using GroupSwitch.Business.AI.Settings.Interfaces;
using GroupSwitch.Business.AI.Settings.Models;
using Microsoft.Extensions.Options;
using System.Text.RegularExpressions;

namespace GroupSwitch.Business.AI.Settings.Services
{
	public partial class AiSettingsService : IAiSettingsService
	{
		private const string GroqKeyPrefix = "gsk_";
		private const int ModelMaxLength = 100;
		private const int ApiKeyMaxLength = 200;

		private readonly IAiSettingsStore _store;
		private readonly AiOptions _aiOptions;
		private readonly GroqOptions _groqOptions;

		public AiSettingsService(IAiSettingsStore store, IOptions<AiOptions> aiOptions, IOptions<GroqOptions> groqOptions)
		{
			_store = store;
			_aiOptions = aiOptions.Value;
			_groqOptions = groqOptions.Value;
		}

		public async Task<EffectiveAiSettings> GetAsync(CancellationToken cancellationToken)
		{
			StoredAiSettings? stored = await _store.LoadAsync(cancellationToken);

			return stored is null ? FromConfiguration() : FromStored(stored);
		}

		public async Task<EffectiveAiSettings> UpdateAsync(AiProviderKind provider, string model, string? newApiKey, CancellationToken cancellationToken)
		{
			string cleanModel = ValidateModel(model);
			string? cleanKey = string.IsNullOrWhiteSpace(newApiKey) ? null : ValidateKey(newApiKey, provider);

			// Only a key typed by the admin is written to the store; a key from configuration stays in configuration.
			StoredAiSettings? stored = await _store.LoadAsync(cancellationToken);
			string? keyToStore = cleanKey ?? stored?.ApiKey;
			string? keyInUse = keyToStore ?? FromConfiguration().ApiKey;

			if (provider == AiProviderKind.Groq && string.IsNullOrEmpty(keyInUse))
			{
				throw new InvalidAiSettingsException("An API key is required to use Groq.");
			}

			await _store.SaveAsync(new StoredAiSettings(provider, cleanModel, keyToStore), cancellationToken);

			return await GetAsync(cancellationToken);
		}

		public async Task<EffectiveAiSettings> ResetAsync(CancellationToken cancellationToken)
		{
			await _store.DeleteAsync(cancellationToken);

			return FromConfiguration();
		}

		private EffectiveAiSettings FromConfiguration()
		{
			AiProviderKind provider = Enum.TryParse(_aiOptions.Mode, ignoreCase: true, out AiProviderKind parsed) ? parsed : AiProviderKind.Fake;
			string? apiKey = string.IsNullOrWhiteSpace(_groqOptions.ApiKey) ? null : _groqOptions.ApiKey;

			return new EffectiveAiSettings(provider, _groqOptions.Model, apiKey, apiKey is null ? AiKeySource.None : AiKeySource.Configuration, IsStored: false);
		}

		private EffectiveAiSettings FromStored(StoredAiSettings stored)
		{
			// A stored settings file without key falls back to the configured key (user-secrets or environment).
			string? apiKey = string.IsNullOrEmpty(stored.ApiKey) ? FromConfiguration().ApiKey : stored.ApiKey;
			AiKeySource source = string.IsNullOrEmpty(stored.ApiKey)
				? (apiKey is null ? AiKeySource.None : AiKeySource.Configuration)
				: AiKeySource.Stored;

			return new EffectiveAiSettings(stored.Provider, stored.Model, apiKey, source, IsStored: true);
		}

		private static string ValidateModel(string model)
		{
			string trimmed = model.Trim();

			if (trimmed.Length == 0 || trimmed.Length > ModelMaxLength || !ModelPattern().IsMatch(trimmed))
			{
				throw new InvalidAiSettingsException("The model name is empty, too long or contains forbidden characters (letters, digits, . _ - / : only).");
			}

			return trimmed;
		}

		// A pasted key often carries spaces, quotes or the <angle brackets> of a documentation placeholder.
		private static string ValidateKey(string apiKey, AiProviderKind provider)
		{
			string trimmed = apiKey.Trim();

			if (trimmed.Length > ApiKeyMaxLength || trimmed.Any(character => char.IsWhiteSpace(character) || character is '<' or '>' or '"' or '\''))
			{
				throw new InvalidAiSettingsException("The API key must not contain spaces, quotes or angle brackets.");
			}

			if (provider == AiProviderKind.Groq && !trimmed.StartsWith(GroqKeyPrefix, StringComparison.Ordinal))
			{
				throw new InvalidAiSettingsException("A Groq API key starts with 'gsk_'. Create one at console.groq.com/keys.");
			}

			return trimmed;
		}

		[GeneratedRegex(@"^[A-Za-z0-9._:/\-]+$")]
		private static partial Regex ModelPattern();
	}
}
