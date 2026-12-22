using GroupSwitch.Business.AI.Settings.Models;
using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.Settings
{
	// The API key is never returned: only a masked form and where it comes from.
	public record AiSettingsResponse(
		string Provider,
		string Model,
		bool HasApiKey,
		string? MaskedApiKey,
		string KeySource,
		bool IsStored,
		IReadOnlyList<string> AvailableProviders)
	{
		public static AiSettingsResponse FromModel(EffectiveAiSettings settings)
		{
			return new AiSettingsResponse(
				settings.Provider.ToString(),
				settings.Model,
				!string.IsNullOrEmpty(settings.ApiKey),
				settings.MaskedApiKey,
				settings.KeySource.ToString(),
				settings.IsStored,
				Enum.GetNames<AiProviderKind>());
		}
	}

	// ApiKey null or empty keeps the key already in use.
	public record UpdateAiSettingsRequest(
		[Required] AiProviderKind Provider,
		[Required, MaxLength(100)] string Model,
		[MaxLength(200)] string? ApiKey);

	public record AiConnectionTestResponse(bool Success, string Message, string Provider, string Model, long DurationMilliseconds);
}
