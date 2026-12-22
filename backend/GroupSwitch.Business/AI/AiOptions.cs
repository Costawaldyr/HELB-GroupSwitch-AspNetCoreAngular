namespace GroupSwitch.Business.AI;

// Defaults of the AI feature, from configuration. Mode is only the default: settings saved by an admin take precedence.
public class AiOptions
{
	public const string SectionName = "Ai";

	public string Mode { get; set; } = "Fake";

	// Where the encrypted admin settings are written. Empty means the per-user application data folder.
	public string SettingsPath { get; set; } = string.Empty;
}
