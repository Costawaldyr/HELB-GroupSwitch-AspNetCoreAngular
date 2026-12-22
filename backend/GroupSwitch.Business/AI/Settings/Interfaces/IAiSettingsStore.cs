using GroupSwitch.Business.AI.Settings.Models;

namespace GroupSwitch.Business.AI.Settings.Interfaces
{
	// Persistence of the settings an admin saved from the frontend (implemented by the Api: encrypted file).
	public interface IAiSettingsStore
	{
		Task<StoredAiSettings?> LoadAsync(CancellationToken cancellationToken);
		Task SaveAsync(StoredAiSettings settings, CancellationToken cancellationToken);
		Task DeleteAsync(CancellationToken cancellationToken);
	}
}
