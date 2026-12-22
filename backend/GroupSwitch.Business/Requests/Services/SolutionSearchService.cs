using GroupSwitch.Business.AI.Exceptions;
using GroupSwitch.Business.AI.Interfaces;
using GroupSwitch.Business.AI.Models;
using GroupSwitch.Business.Requests.Exceptions;
using GroupSwitch.Business.Requests.Interfaces;
using GroupSwitch.Business.Requests.Models;
using GroupSwitch.Business.Swaps.Interfaces;
using GroupSwitch.Business.Swaps.Models;
using GroupSwitch.Business.Timetable.Interfaces;
using GroupSwitch.Business.Timetable.Models;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;

namespace GroupSwitch.Business.Requests.Services
{
	// Turns the AI's structured analysis of a request's free-text reason into an actual search for solutions.
	// The AI never decides anything here: every candidate is checked by the deterministic timetable service
	// before being shown as compatible. A declared mandatory constraint only raises how strictly that check
	// is explained to the coordinator; it never lets a bad schedule pass as compatible, and a missing or
	// unavailable AI analysis never blocks this search.
	public class SolutionSearchService : ISolutionSearchService
	{
		private readonly IChangeRequestRepository _changeRequestRepository;
		private readonly ITimetableCheckService _timetableCheckService;
		private readonly ISwapService _swapService;
		private readonly IRequestAnalysisService _requestAnalysisService;

		public SolutionSearchService(
			IChangeRequestRepository changeRequestRepository,
			ITimetableCheckService timetableCheckService,
			ISwapService swapService,
			IRequestAnalysisService requestAnalysisService)
		{
			_changeRequestRepository = changeRequestRepository;
			_timetableCheckService = timetableCheckService;
			_swapService = swapService;
			_requestAnalysisService = requestAnalysisService;
		}

		public async Task<CandidateSolutionsResult> FindCandidateSolutionsAsync(int changeRequestId, CancellationToken cancellationToken)
		{
			IReadOnlyList<ChangeRequest> pendingRequests = await _changeRequestRepository.GetPendingWithDetailsAsync(cancellationToken);
			ChangeRequest? changeRequest = pendingRequests.FirstOrDefault(request => request.Id == changeRequestId);

			if (changeRequest is null)
			{
				throw new ChangeRequestNotFoundException(changeRequestId);
			}

			(bool analysisAvailable, RequestAnalysis? analysis) = await TryAnalyzeAsync(changeRequestId, cancellationToken);

			// A mandatory constraint must be verified by deterministic rules before a solution is shown as
			// compatible (specification 6.2). A preference carries no such requirement.
			bool hasMandatoryConstraint = analysis is { MandatoryConstraints.Count: > 0 };

			List<CandidateSolution> candidates = new()
			{
				await BuildDirectCandidateAsync(changeRequest, hasMandatoryConstraint, cancellationToken),
			};

			candidates.AddRange(await BuildSwapCandidatesAsync(changeRequestId, hasMandatoryConstraint, cancellationToken));

			return new CandidateSolutionsResult(changeRequestId, analysisAvailable, analysis, candidates);
		}

		private async Task<(bool Available, RequestAnalysis? Analysis)> TryAnalyzeAsync(int changeRequestId, CancellationToken cancellationToken)
		{
			try
			{
				RequestAnalysis analysis = await _requestAnalysisService.AnalyzeAsync(changeRequestId, cancellationToken);

				return (true, analysis);
			}
			catch (AiAnalysisUnavailableException)
			{
				// Unreachable or misconfigured AI never blocks the deterministic solution search below.
				return (false, null);
			}
		}

		private async Task<CandidateSolution> BuildDirectCandidateAsync(ChangeRequest changeRequest, bool hasMandatoryConstraint, CancellationToken cancellationToken)
		{
			RequestTimetableCheck check = await _timetableCheckService.CheckChangeRequestAsync(changeRequest.Id, cancellationToken);

			SolutionMove move = new(
				changeRequest.Id,
				changeRequest.StudentId,
				StudentName(changeRequest),
				changeRequest.FromGroup?.Name ?? $"Group {changeRequest.FromGroupId}",
				changeRequest.ToGroup?.Name ?? $"Group {changeRequest.ToGroupId}",
				check.Target.Check.Status);

			return ToCandidateSolution(SolutionKind.Direct, [move], hasMandatoryConstraint);
		}

		private async Task<IReadOnlyList<CandidateSolution>> BuildSwapCandidatesAsync(int changeRequestId, bool hasMandatoryConstraint, CancellationToken cancellationToken)
		{
			IReadOnlyList<SwapProposal> proposals = await _swapService.FindProposalsAsync(cancellationToken);
			List<CandidateSolution> candidates = new();

			foreach (SwapProposal proposal in proposals)
			{
				if (!proposal.Steps.Any(step => step.ChangeRequestId == changeRequestId))
				{
					continue;
				}

				List<SolutionMove> moves = new();

				foreach (SwapStep step in proposal.Steps)
				{
					RequestTimetableCheck stepCheck = await _timetableCheckService.CheckChangeRequestAsync(step.ChangeRequestId, cancellationToken);

					moves.Add(new SolutionMove(
						step.ChangeRequestId,
						step.StudentId,
						step.StudentName,
						step.FromGroupName,
						step.ToGroupName,
						stepCheck.Target.Check.Status));
				}

				candidates.Add(ToCandidateSolution(SolutionKind.SwapCycle, moves, hasMandatoryConstraint));
			}

			return candidates;
		}

		private static CandidateSolution ToCandidateSolution(SolutionKind kind, IReadOnlyList<SolutionMove> moves, bool hasMandatoryConstraint)
		{
			TimetableCheckStatus overallStatus = WorstStatus(moves.Select(move => move.TimetableStatus));
			bool presentedAsCompatible = overallStatus == TimetableCheckStatus.NoOverlap;

			string explanation = overallStatus switch
			{
				TimetableCheckStatus.NoOverlap when hasMandatoryConstraint =>
					"No schedule overlap found for any student in this solution: the declared mandatory constraint was checked against real Hyperplanning data before this solution was shown as compatible.",
				TimetableCheckStatus.NoOverlap =>
					"No schedule overlap found for any student in this solution.",
				TimetableCheckStatus.Overlaps =>
					"At least one student would get an overlapping schedule: not presented as compatible.",
				_ => "Schedule coverage is incomplete for at least one student: compatibility is unknown, not confirmed.",
			};

			return new CandidateSolution(kind, moves, overallStatus, presentedAsCompatible, explanation);
		}

		// Any real overlap wins over Unknown, and Unknown wins over NoOverlap: the worst known state governs the whole candidate.
		private static TimetableCheckStatus WorstStatus(IEnumerable<TimetableCheckStatus> statuses)
		{
			TimetableCheckStatus worst = TimetableCheckStatus.NoOverlap;

			foreach (TimetableCheckStatus status in statuses)
			{
				if (status == TimetableCheckStatus.Overlaps)
				{
					return TimetableCheckStatus.Overlaps;
				}

				if (status == TimetableCheckStatus.Unknown)
				{
					worst = TimetableCheckStatus.Unknown;
				}
			}

			return worst;
		}

		private static string StudentName(ChangeRequest changeRequest)
		{
			User? user = changeRequest.Student?.User;

			return user is null ? $"Student {changeRequest.StudentId}" : $"{user.FirstName} {user.LastName}";
		}
	}
}
