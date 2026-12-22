namespace GroupSwitch.Business.AI.Models;

// What the AI understood from the free-text reason of a change request.
// It is information for the coordinator, never a decision: the backend rules still decide.
public record RequestAnalysis(
	string Summary,
	IReadOnlyList<string> Preferences,
	IReadOnlyList<string> MandatoryConstraints,
	IReadOnlyList<string> MentionedActivities,
	IReadOnlyList<string> PointsToVerify,
	IReadOnlyList<string> MissingInformation);
