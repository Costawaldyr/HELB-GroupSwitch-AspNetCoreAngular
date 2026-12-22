using GroupSwitch.Business.AI.Settings.Models;

namespace GroupSwitch.Business.AI.Settings.Interfaces
{
	public interface IAiSettingsService
	{
		Task<EffectiveAiSettings> GetAsync(CancellationToken cancellationToken);

		// newApiKey null or empty keeps the key already in use.
		Task<EffectiveAiSettings> UpdateAsync(AiProviderKind provider, string model, string? newApiKey, CancellationToken cancellationToken);

		// Forgets what the admin saved: configuration values apply again.
		Task<EffectiveAiSettings> ResetAsync(CancellationToken cancellationToken);
	}
}
