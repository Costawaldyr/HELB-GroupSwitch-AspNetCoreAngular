namespace GroupSwitch.Business.Distribution.Models
{
	// A student waiting for a first placement. CategoryCodes are the virtual categories used to balance the groups.
	public record DistributionStudent(int StudentId, string Name, IReadOnlyList<string> CategoryCodes);

	public record DistributionGroup(int GroupId, string Name, int? Capacity, int AssignedCount);

	public record PlannedPlacement(int StudentId, string StudentName, int GroupId, string GroupName, string? CategoryCode);

	public record UnplacedStudent(int StudentId, string StudentName, string Reason);

	// Headcount of a group before and after the plan.
	public record GroupLoad(int GroupId, string GroupName, int? Capacity, int AssignedCount, int AddedCount);

	public record DistributionPlan(
		int StudyBlockId,
		string StudyBlockName,
		int Seed,
		IReadOnlyList<PlannedPlacement> Placements,
		IReadOnlyList<UnplacedStudent> Unplaced,
		IReadOnlyList<GroupLoad> GroupLoads);
}
