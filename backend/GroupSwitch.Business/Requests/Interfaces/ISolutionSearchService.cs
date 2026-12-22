using GroupSwitch.Business.Requests.Models;

namespace GroupSwitch.Business.Requests.Interfaces
{
	public interface ISolutionSearchService
	{
		// Finds candidate solutions (the request's own target group, and any swap cycle that satisfies it),
		// each checked against the real Hyperplanning timetable, next to the AI's analysis of the free-text reason.
		Task<CandidateSolutionsResult> FindCandidateSolutionsAsync(int changeRequestId, CancellationToken cancellationToken);
	}
}
