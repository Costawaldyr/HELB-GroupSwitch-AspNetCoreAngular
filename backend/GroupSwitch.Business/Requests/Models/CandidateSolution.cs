using GroupSwitch.Business.AI.Models;
using GroupSwitch.Business.Timetable.Models;

namespace GroupSwitch.Business.Requests.Models
{
	public enum SolutionKind
	{
		Direct,
		SwapCycle,
	}

	// One student's move inside a candidate solution, with its deterministic schedule check.
	public record SolutionMove(
		int ChangeRequestId,
		int StudentId,
		string StudentName,
		string FromGroupName,
		string ToGroupName,
		TimetableCheckStatus TimetableStatus);

	// A candidate solution for one change request: either its own target group, or a swap cycle that satisfies it.
	// PresentedAsCompatible is true only when every move's schedule was checked and found free of overlap: the AI
	// never decides this, it is the same deterministic TimetableCheckStatus already used elsewhere in the project.
	public record CandidateSolution(
		SolutionKind Kind,
		IReadOnlyList<SolutionMove> Moves,
		TimetableCheckStatus OverallTimetableStatus,
		bool PresentedAsCompatible,
		string Explanation);

	// What the solution search for one change request returns: the candidates found, next to the AI's structured
	// reading of the student's free-text reason (when available) so the coordinator sees both side by side.
	public record CandidateSolutionsResult(
		int ChangeRequestId,
		bool AiAnalysisAvailable,
		RequestAnalysis? Analysis,
		IReadOnlyList<CandidateSolution> Candidates);
}
