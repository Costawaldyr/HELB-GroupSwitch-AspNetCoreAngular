using Microsoft.Extensions.Options;

namespace GroupSwitch.Business.AI.Providers.Groq;

public class GroqOptionsValidator : IValidateOptions<GroqOptions>
{
	public ValidateOptionsResult Validate(string? name, GroqOptions options)
	{
		List<string> errors = [];

		if (string.IsNullOrWhiteSpace(options.ApiKey))
		{
			errors.Add("Groq:ApiKey is required when Ai:Mode is 'Groq' (set it with dotnet user-secrets).");
		}

		if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out Uri? baseUri)
			|| baseUri.Scheme != Uri.UriSchemeHttps
			|| !options.BaseUrl.EndsWith('/'))
		{
			errors.Add("Groq:BaseUrl must be an absolute https address ending with '/'.");
		}

		if (string.IsNullOrWhiteSpace(options.Model))
		{
			errors.Add("Groq:Model is required.");
		}

		if (options.TimeoutSeconds <= 0)
		{
			errors.Add("Groq:TimeoutSeconds must be greater than 0.");
		}

		return errors.Count > 0 ? ValidateOptionsResult.Fail(errors) : ValidateOptionsResult.Success;
	}
}
