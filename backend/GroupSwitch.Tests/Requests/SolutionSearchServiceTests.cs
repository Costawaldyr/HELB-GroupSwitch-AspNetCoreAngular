using GroupSwitch.Business.AI.Exceptions;
using GroupSwitch.Business.AI.Interfaces;
using GroupSwitch.Business.AI.Models;
using GroupSwitch.Business.Requests.Exceptions;
using GroupSwitch.Business.Requests.Models;
using GroupSwitch.Business.Requests.Services;
using GroupSwitch.Business.Swaps.Interfaces;
using GroupSwitch.Business.Swaps.Models;
using GroupSwitch.Business.Timetable.Interfaces;
using GroupSwitch.Business.Timetable.Models;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Entities.Enums;
using GroupSwitch.Data.Repositories.Interfaces;
using Moq;
using Xunit;

namespace GroupSwitch.Tests.Requests
{
	public class SolutionSearchServiceTests
	{
		private const int ChangeRequestId = 7;
		private const int StudentId = 42;

		private readonly Mock<IChangeRequestRepository> _changeRequestRepository = new();
		private readonly Mock<ITimetableCheckService> _timetableCheckService = new();
		private readonly Mock<ISwapService> _swapService = new();
		private readonly Mock<IRequestAnalysisService> _requestAnalysisService = new();

		public SolutionSearchServiceTests()
		{
			_swapService.Setup(service => service.FindProposalsAsync(It.IsAny<CancellationToken>()))
				.ReturnsAsync(Array.Empty<SwapProposal>());
		}

		[Fact]
		public async Task FindCandidateSolutionsAsync_Should_ThrowNotFound_When_TheRequestIsNotPending()
		{
			_changeRequestRepository
				.Setup(repository => repository.GetPendingWithDetailsAsync(It.IsAny<CancellationToken>()))
				.ReturnsAsync(Array.Empty<ChangeRequest>());

			await Assert.ThrowsAsync<ChangeRequestNotFoundException>(() =>
				CreateService().FindCandidateSolutionsAsync(ChangeRequestId, CancellationToken.None));
		}

		[Fact]
		public async Task FindCandidateSolutionsAsync_Should_ReturnDirectCandidate_PresentedAsCompatible_When_ThereIsNoOverlap()
		{
			SetupPendingRequest();
			SetupTimetableCheck(ChangeRequestId, TimetableCheckStatus.NoOverlap);
			SetupAnalysis(new RequestAnalysis("summary", [], [], [], [], []));

			CandidateSolutionsResult result = await CreateService().FindCandidateSolutionsAsync(ChangeRequestId, CancellationToken.None);

			CandidateSolution direct = Assert.Single(result.Candidates);
			Assert.Equal(SolutionKind.Direct, direct.Kind);
			Assert.True(direct.PresentedAsCompatible);
			Assert.Equal(TimetableCheckStatus.NoOverlap, direct.OverallTimetableStatus);
		}

		[Fact]
		public async Task FindCandidateSolutionsAsync_Should_NeverPresentAsCompatible_When_ThereIsAnOverlap_EvenWithoutAMandatoryConstraint()
		{
			SetupPendingRequest();
			SetupTimetableCheck(ChangeRequestId, TimetableCheckStatus.Overlaps);
			SetupAnalysis(new RequestAnalysis("summary", [], [], [], [], []));

			CandidateSolutionsResult result = await CreateService().FindCandidateSolutionsAsync(ChangeRequestId, CancellationToken.None);

			CandidateSolution direct = Assert.Single(result.Candidates);
			Assert.False(direct.PresentedAsCompatible);
		}

		[Fact]
		public async Task FindCandidateSolutionsAsync_Should_ExplainTheMandatoryConstraintWasChecked_When_OneIsDeclaredAndScheduleIsFree()
		{
			SetupPendingRequest();
			SetupTimetableCheck(ChangeRequestId, TimetableCheckStatus.NoOverlap);
			SetupAnalysis(new RequestAnalysis("summary", [], ["must keep Advanced Programming"], [], [], []));

			CandidateSolutionsResult result = await CreateService().FindCandidateSolutionsAsync(ChangeRequestId, CancellationToken.None);

			CandidateSolution direct = Assert.Single(result.Candidates);
			Assert.True(direct.PresentedAsCompatible);
			Assert.Contains("mandatory constraint", direct.Explanation);
		}

		[Fact]
		public async Task FindCandidateSolutionsAsync_Should_StillSearch_When_TheAiAnalysisIsUnavailable()
		{
			SetupPendingRequest();
			SetupTimetableCheck(ChangeRequestId, TimetableCheckStatus.NoOverlap);
			_requestAnalysisService
				.Setup(service => service.AnalyzeAsync(ChangeRequestId, It.IsAny<CancellationToken>()))
				.ThrowsAsync(new AiAnalysisUnavailableException("down"));

			CandidateSolutionsResult result = await CreateService().FindCandidateSolutionsAsync(ChangeRequestId, CancellationToken.None);

			Assert.False(result.AiAnalysisAvailable);
			Assert.Null(result.Analysis);
			Assert.Single(result.Candidates);
		}

		[Fact]
		public async Task FindCandidateSolutionsAsync_Should_IncludeOnlySwapCyclesThatContainTheRequest()
		{
			SetupPendingRequest();
			SetupTimetableCheck(ChangeRequestId, TimetableCheckStatus.NoOverlap);
			SetupAnalysis(new RequestAnalysis("summary", [], [], [], [], []));

			SwapStep ownStep = new(ChangeRequestId, StudentId, "Alice Jacobs", 10, "Group A", 11, "Group B");
			SwapStep otherStep = new(8, 43, "Bob Mertens", 11, "Group B", 12, "Group C");
			SwapStep otherStep2 = new(9, 44, "Carlo Smits", 12, "Group C", 10, "Group A");
			SwapProposal matchingCycle = new(1, "Block one", [ownStep, otherStep, otherStep2]);
			SwapProposal unrelatedCycle = new(1, "Block one", [
				new SwapStep(20, 50, "Dana Peeters", 10, "Group A", 11, "Group B"),
				new SwapStep(21, 51, "Eli Claes", 11, "Group B", 12, "Group C"),
				new SwapStep(22, 52, "Fay Goossens", 12, "Group C", 10, "Group A"),
			]);
			_swapService.Setup(service => service.FindProposalsAsync(It.IsAny<CancellationToken>()))
				.ReturnsAsync([matchingCycle, unrelatedCycle]);
			SetupTimetableCheck(8, TimetableCheckStatus.NoOverlap);
			SetupTimetableCheck(9, TimetableCheckStatus.NoOverlap);

			CandidateSolutionsResult result = await CreateService().FindCandidateSolutionsAsync(ChangeRequestId, CancellationToken.None);

			Assert.Equal(2, result.Candidates.Count); // the direct candidate, plus only the matching cycle
			CandidateSolution swapCandidate = Assert.Single(result.Candidates, candidate => candidate.Kind == SolutionKind.SwapCycle);
			Assert.Equal(3, swapCandidate.Moves.Count);
		}

		private void SetupPendingRequest()
		{
			StudentGroup fromGroup = new() { Id = 10, Name = "Group A" };
			StudentGroup toGroup = new() { Id = 11, Name = "Group B" };
			User user = new() { FirstName = "Alice", LastName = "Jacobs" };
			Student student = new() { Id = StudentId, User = user };

			ChangeRequest changeRequest = new()
			{
				Id = ChangeRequestId,
				StudentId = StudentId,
				Student = student,
				FromGroupId = fromGroup.Id,
				FromGroup = fromGroup,
				ToGroupId = toGroup.Id,
				ToGroup = toGroup,
				Status = ChangeRequestStatus.Pending,
			};

			_changeRequestRepository
				.Setup(repository => repository.GetPendingWithDetailsAsync(It.IsAny<CancellationToken>()))
				.ReturnsAsync([changeRequest]);
		}

		private void SetupTimetableCheck(int changeRequestId, TimetableCheckStatus targetStatus)
		{
			TimetableCheck check = new(targetStatus, [], [], "message");
			GroupTimetableCheck group = new(0, "group", check);
			RequestTimetableCheck result = new(changeRequestId, [], group, group);

			_timetableCheckService
				.Setup(service => service.CheckChangeRequestAsync(changeRequestId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(result);
		}

		private void SetupAnalysis(RequestAnalysis analysis)
		{
			_requestAnalysisService
				.Setup(service => service.AnalyzeAsync(ChangeRequestId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(analysis);
		}

		private SolutionSearchService CreateService()
		{
			return new SolutionSearchService(
				_changeRequestRepository.Object,
				_timetableCheckService.Object,
				_swapService.Object,
				_requestAnalysisService.Object);
		}
	}
}
