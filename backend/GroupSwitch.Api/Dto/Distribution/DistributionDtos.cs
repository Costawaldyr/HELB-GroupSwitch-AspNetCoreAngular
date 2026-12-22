using GroupSwitch.Business.Distribution.Models;
using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.Distribution
{
	public record PreviewDistributionRequest([Range(1, int.MaxValue)] int StudyBlockId, int? Seed);

	public record ApplyDistributionRequest([Range(1, int.MaxValue)] int StudyBlockId, int Seed);

	public record PlacementResponse(int StudentId, string StudentName, int GroupId, string GroupName, string? CategoryCode);

	public record UnplacedStudentResponse(int StudentId, string StudentName, string Reason);

	public record GroupLoadResponse(int GroupId, string GroupName, int? Capacity, int AssignedCount, int AddedCount);

	public record DistributionPlanResponse(
		int StudyBlockId,
		string StudyBlockName,
		int Seed,
		IReadOnlyList<PlacementResponse> Placements,
		IReadOnlyList<UnplacedStudentResponse> Unplaced,
		IReadOnlyList<GroupLoadResponse> GroupLoads)
	{
		public static DistributionPlanResponse FromModel(DistributionPlan plan)
		{
			return new DistributionPlanResponse(
				plan.StudyBlockId,
				plan.StudyBlockName,
				plan.Seed,
				plan.Placements.Select(placement => new PlacementResponse(placement.StudentId, placement.StudentName, placement.GroupId, placement.GroupName, placement.CategoryCode)).ToList(),
				plan.Unplaced.Select(student => new UnplacedStudentResponse(student.StudentId, student.StudentName, student.Reason)).ToList(),
				plan.GroupLoads.Select(load => new GroupLoadResponse(load.GroupId, load.GroupName, load.Capacity, load.AssignedCount, load.AddedCount)).ToList());
		}
	}
}
