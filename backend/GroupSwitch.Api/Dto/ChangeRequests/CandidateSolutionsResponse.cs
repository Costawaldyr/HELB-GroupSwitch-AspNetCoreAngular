using GroupSwitch.Business.Requests.Models;

namespace GroupSwitch.Api.Dto.ChangeRequests;

public record SolutionMoveResponse(
	int ChangeRequestId,
	int StudentId,
	string StudentName,
	string FromGroupName,
	string ToGroupName,
	string TimetableStatus)
{
	public static SolutionMoveResponse FromModel(SolutionMove move)
	{
		return new SolutionMoveResponse(
			move.ChangeRequestId,
			move.StudentId,
			move.StudentName,
			move.FromGroupName,
			move.ToGroupName,
			move.TimetableStatus.ToString());
	}
}

public record CandidateSolutionResponse(
	string Kind,
	IReadOnlyList<SolutionMoveResponse> Moves,
	string OverallTimetableStatus,
	bool PresentedAsCompatible,
	string Explanation)
{
	public static CandidateSolutionResponse FromModel(CandidateSolution candidate)
	{
		return new CandidateSolutionResponse(
			candidate.Kind.ToString(),
			candidate.Moves.Select(SolutionMoveResponse.FromModel).ToList(),
			candidate.OverallTimetableStatus.ToString(),
			candidate.PresentedAsCompatible,
			candidate.Explanation);
	}
}

// Candidate solutions for one change request, next to the AI's reading of its free-text reason (when available),
// so the coordinator sees both side by side: the suggestion and its deterministic verification.
public record CandidateSolutionsResponse(
	int ChangeRequestId,
	bool AiAnalysisAvailable,
	RequestAnalysisResponse? Analysis,
	IReadOnlyList<CandidateSolutionResponse> Candidates)
{
	public static CandidateSolutionsResponse FromModel(CandidateSolutionsResult result)
	{
		return new CandidateSolutionsResponse(
			result.ChangeRequestId,
			result.AiAnalysisAvailable,
			result.Analysis is null ? null : RequestAnalysisResponse.FromModel(result.Analysis),
			result.Candidates.Select(CandidateSolutionResponse.FromModel).ToList());
	}
}
