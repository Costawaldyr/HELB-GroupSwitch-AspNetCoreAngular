using GroupSwitch.Business.Swaps.Models;

namespace GroupSwitch.Business.Swaps.Interfaces
{
	public interface ISwapService
	{
		Task<IReadOnlyList<SwapProposal>> FindProposalsAsync(CancellationToken cancellationToken);

		// Applies every change request of the cycle, or none of them. Returns the student ids that were moved.
		Task<IReadOnlyList<int>> ApplyAsync(IReadOnlyList<int> changeRequestIds, CancellationToken cancellationToken);
	}
}
