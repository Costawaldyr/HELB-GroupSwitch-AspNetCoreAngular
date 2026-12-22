using GroupSwitch.Business.AI.Interfaces;
using GroupSwitch.Business.AI.Models;

namespace GroupSwitch.Business.AI.Providers.Fake;

// Deterministic analyzer used in tests, demos and when no AI provider is configured (Ai:Mode = Fake).
public class FakeRequestAnalyzer : IRequestAnalyzer
{
	private const int ExcerptLength = 120;

	public Task<RequestAnalysis> AnalyzeAsync(string requestText, CancellationToken cancellationToken)
	{
		string excerpt = requestText.Length <= ExcerptLength ? requestText : requestText[..ExcerptLength] + "…";

		RequestAnalysis analysis = new(
			Summary: $"Simulated analysis (no AI provider). The student wrote: {excerpt}",
			Preferences: ["Simulated preference"],
			MandatoryConstraints: ["Same study block"],
			MentionedActivities: [],
			PointsToVerify: ["Capacity of the requested group", "Timetable compatibility"],
			MissingInformation: ["Simulated missing information"]);

		return Task.FromResult(analysis);
	}
}
