namespace GroupSwitch.Business.AI.Settings.Models
{
	public enum AiProviderKind
	{
		Fake,
		Groq,
	}

	public enum AiKeySource
	{
		None,
		Stored,
		Configuration,
	}

	// What an admin saved (encrypted at rest). ApiKey is null when the admin never entered one.
	public record StoredAiSettings(AiProviderKind Provider, string Model, string? ApiKey);

	// Settings in use: stored values first, then configuration (appsettings, user-secrets, environment).
	public record EffectiveAiSettings(AiProviderKind Provider, string Model, string? ApiKey, AiKeySource KeySource, bool IsStored)
	{
		private const int MinimumLengthToShowEnds = 12;
		private const int VisibleCharacters = 4;

		// Never expose the whole key: only its beginning (the provider prefix) and its end.
		public string? MaskedApiKey => MaskKey(ApiKey);

		public static string? MaskKey(string? apiKey)
		{
			if (string.IsNullOrEmpty(apiKey))
			{
				return null;
			}

			return apiKey.Length < MinimumLengthToShowEnds
				? "••••"
				: $"{apiKey[..VisibleCharacters]}…{apiKey[^VisibleCharacters..]}";
		}
	}
}
