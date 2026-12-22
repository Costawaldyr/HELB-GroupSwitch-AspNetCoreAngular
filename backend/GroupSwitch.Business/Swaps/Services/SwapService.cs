using GroupSwitch.Business.Requests.Exceptions;
using GroupSwitch.Business.Swaps.Exceptions;
using GroupSwitch.Business.Swaps.Interfaces;
using GroupSwitch.Business.Swaps.Models;
using GroupSwitch.Business.Swaps.Rules;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Entities.Enums;
using GroupSwitch.Data.Repositories.Interfaces;

namespace GroupSwitch.Business.Swaps.Services
{
	public class SwapService : ISwapService
	{
		private readonly IChangeRequestRepository _changeRequestRepository;
		private readonly TimeProvider _timeProvider;

		public SwapService(IChangeRequestRepository changeRequestRepository, TimeProvider timeProvider)
		{
			_changeRequestRepository = changeRequestRepository;
			_timeProvider = timeProvider;
		}

		public async Task<IReadOnlyList<SwapProposal>> FindProposalsAsync(CancellationToken cancellationToken)
		{
			IReadOnlyList<ChangeRequest> pendingRequests = await _changeRequestRepository.GetPendingWithDetailsAsync(cancellationToken);

			return SwapCycleFinder.FindCycles(pendingRequests)
				.Select(ToProposal)
				.ToList();
		}

		public async Task<IReadOnlyList<int>> ApplyAsync(IReadOnlyList<int> changeRequestIds, CancellationToken cancellationToken)
		{
			List<int> distinctIds = changeRequestIds.Distinct().ToList();

			if (distinctIds.Count != changeRequestIds.Count)
			{
				throw new InvalidSwapProposalException("a request cannot be used twice.");
			}

			IReadOnlyList<ChangeRequest> changeRequests = await _changeRequestRepository.GetByIdsAsync(distinctIds, cancellationToken);

			EnsureAllRequestsExist(distinctIds, changeRequests);
			EnsureStillApplicable(changeRequests);

			if (!SwapCycleFinder.IsClosedCycle(changeRequests.ToList()))
			{
				throw new InvalidSwapProposalException("the requests do not form a closed cycle of groups.");
			}

			DateTime decidedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

			foreach (ChangeRequest changeRequest in changeRequests)
			{
				changeRequest.Assignment!.StudentGroupId = changeRequest.ToGroupId;
				changeRequest.Status = ChangeRequestStatus.Approved;
				changeRequest.DecidedAtUtc = decidedAtUtc;
			}

			// One SaveChanges is one database transaction: every assignment moves, or none does.
			await _changeRequestRepository.SaveChangesAsync(cancellationToken);

			return changeRequests.Select(changeRequest => changeRequest.StudentId).ToList();
		}

		private static void EnsureAllRequestsExist(List<int> requestedIds, IReadOnlyList<ChangeRequest> changeRequests)
		{
			if (requestedIds.Count < SwapCycleFinder.MinimumCycleLength)
			{
				throw new InvalidSwapProposalException("a swap needs at least three requests.");
			}

			int? missingId = requestedIds.Cast<int?>().FirstOrDefault(id => changeRequests.All(request => request.Id != id));

			if (missingId is not null)
			{
				throw new ChangeRequestNotFoundException(missingId.Value);
			}
		}

		// Persisted state is checked again: the proposal may be older than a decision or a manual assignment change.
		private static void EnsureStillApplicable(IReadOnlyList<ChangeRequest> changeRequests)
		{
			foreach (ChangeRequest changeRequest in changeRequests)
			{
				if (changeRequest.Status != ChangeRequestStatus.Pending)
				{
					throw new ChangeRequestAlreadyDecidedException(changeRequest.Id);
				}

				if (changeRequest.Assignment!.StudentGroupId != changeRequest.FromGroupId)
				{
					throw new ChangeRequestOutdatedException(changeRequest.Id);
				}
			}

			if (changeRequests.Select(request => request.Assignment!.StudyBlockId).Distinct().Count() != 1)
			{
				throw new InvalidSwapProposalException("all requests must belong to the same study block.");
			}
		}

		private static SwapProposal ToProposal(IReadOnlyList<ChangeRequest> cycle)
		{
			StudyBlock? studyBlock = cycle[0].Assignment!.StudyBlock;

			return new SwapProposal(
				cycle[0].Assignment!.StudyBlockId,
				studyBlock?.Name ?? $"Block {cycle[0].Assignment!.StudyBlockId}",
				cycle.Select(ToStep).ToList());
		}

		private static SwapStep ToStep(ChangeRequest changeRequest)
		{
			User? user = changeRequest.Student?.User;
			string studentName = user is null ? $"Student {changeRequest.StudentId}" : $"{user.FirstName} {user.LastName}";

			return new SwapStep(
				changeRequest.Id,
				changeRequest.StudentId,
				studentName,
				changeRequest.FromGroupId,
				changeRequest.FromGroup?.Name ?? $"Group {changeRequest.FromGroupId}",
				changeRequest.ToGroupId,
				changeRequest.ToGroup?.Name ?? $"Group {changeRequest.ToGroupId}");
		}
	}
}
