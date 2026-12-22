using GroupSwitch.Business.AI.Models;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace GroupSwitch.Business.AI.Services;

// Validates and normalizes the JSON produced by any AI provider.
// The model output is untrusted data: only a well-formed, bounded analysis gets through.
public static class RequestAnalysisParser
{
	public const int MaximumListItems = 5;
	public const int MaximumTextLength = 300;

	private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

	public static bool TryParse(string json, [NotNullWhen(true)] out RequestAnalysis? analysis)
	{
		analysis = null;

		AnalysisPayload? payload;
		try
		{
			payload = JsonSerializer.Deserialize<AnalysisPayload>(json, JsonOptions);
		}
		catch (JsonException)
		{
			return false;
		}

		if (payload is null || string.IsNullOrWhiteSpace(payload.Summary))
		{
			return false;
		}

		analysis = new RequestAnalysis(
			Truncate(payload.Summary.Trim()),
			Clean(payload.Preferences),
			Clean(payload.MandatoryConstraints),
			Clean(payload.MentionedActivities),
			Clean(payload.PointsToVerify),
			Clean(payload.MissingInformation));

		return true;
	}

	private static List<string> Clean(IEnumerable<string?>? items)
	{
		return (items ?? [])
			.Where(item => !string.IsNullOrWhiteSpace(item))
			.Select(item => Truncate(item!.Trim()))
			.Take(MaximumListItems)
			.ToList();
	}

	private static string Truncate(string text)
	{
		return text.Length <= MaximumTextLength ? text : text[..MaximumTextLength] + "…";
	}

	// Shape the AI must follow (see the prompt of the provider). Everything is optional here: validation happens above.
	private sealed record AnalysisPayload(
		string? Summary,
		List<string?>? Preferences,
		List<string?>? MandatoryConstraints,
		List<string?>? MentionedActivities,
		List<string?>? PointsToVerify,
		List<string?>? MissingInformation);
}
