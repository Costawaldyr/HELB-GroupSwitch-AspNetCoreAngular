using GroupSwitch.Business.AI.Models;

namespace GroupSwitch.Api.Dto.ChangeRequests;

// AI analysis of the free-text reason of a request. Administrator only.
public class RequestAnalysisResponse
{
	public string Summary { get; set; } = string.Empty;
	public IReadOnlyList<string> Preferences { get; set; } = [];
	public IReadOnlyList<string> MandatoryConstraints { get; set; } = [];
	public IReadOnlyList<string> MentionedActivities { get; set; } = [];
	public IReadOnlyList<string> PointsToVerify { get; set; } = [];
	public IReadOnlyList<string> MissingInformation { get; set; } = [];

	public static RequestAnalysisResponse FromModel(RequestAnalysis analysis)
	{
		return new RequestAnalysisResponse
		{
			Summary = analysis.Summary,
			Preferences = analysis.Preferences,
			MandatoryConstraints = analysis.MandatoryConstraints,
			MentionedActivities = analysis.MentionedActivities,
			PointsToVerify = analysis.PointsToVerify,
			MissingInformation = analysis.MissingInformation,
		};
	}
}
