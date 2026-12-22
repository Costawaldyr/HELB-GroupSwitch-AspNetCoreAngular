namespace GroupSwitch.Business.Swaps.Models
{
	// One student's move inside a swap: the student leaves FromGroup and takes the place of the next student in the cycle.
	public record SwapStep(
		int ChangeRequestId,
		int StudentId,
		string StudentName,
		int FromGroupId,
		string FromGroupName,
		int ToGroupId,
		string ToGroupName);

	// A closed cycle of pending requests of one block: applying every step keeps each group's headcount unchanged.
	public record SwapProposal(int StudyBlockId, string StudyBlockName, IReadOnlyList<SwapStep> Steps);
}
