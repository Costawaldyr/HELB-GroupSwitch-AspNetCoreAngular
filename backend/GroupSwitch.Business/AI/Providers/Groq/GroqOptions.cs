namespace GroupSwitch.Business.AI.Providers.Groq;

// Configuration of the Groq adapter. ApiKey must come from user-secrets or an environment variable, never from Git.
public class GroqOptions
{
	public const string SectionName = "Groq";

	public string ApiKey { get; set; } = string.Empty;
	public string BaseUrl { get; set; } = "https://api.groq.com/openai/v1/";
	public string Model { get; set; } = "llama-3.1-8b-instant";
	public int TimeoutSeconds { get; set; } = 20;
}
