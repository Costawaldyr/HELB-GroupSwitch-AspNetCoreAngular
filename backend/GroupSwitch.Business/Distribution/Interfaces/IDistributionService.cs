using GroupSwitch.Business.Distribution.Models;

namespace GroupSwitch.Business.Distribution.Interfaces
{
	public interface IDistributionService
	{
		// Nothing is saved. A null seed picks a random one, returned in the plan so the same draw can be applied.
		Task<DistributionPlan> PreviewAsync(int studyBlockId, int? seed, CancellationToken cancellationToken);

		// Plans again with the given seed on the current data, then saves all placements in one transaction.
		Task<DistributionPlan> ApplyAsync(int studyBlockId, int seed, CancellationToken cancellationToken);
	}
}
