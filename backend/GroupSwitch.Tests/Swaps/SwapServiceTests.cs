using GroupSwitch.Business.Requests.Exceptions;
using GroupSwitch.Business.Swaps.Exceptions;
using GroupSwitch.Business.Swaps.Models;
using GroupSwitch.Business.Swaps.Rules;
using GroupSwitch.Business.Swaps.Services;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Entities.Enums;
using GroupSwitch.Data.Repositories.Interfaces;
using Moq;

namespace GroupSwitch.Tests.Swaps
{
	public class SwapServiceTests
	{
		private const int GroupA = 10;
		private const int GroupB = 11;
		private const int GroupC = 12;
		private const int GroupD = 13;
		private const int BlockOne = 1;
		private const int BlockTwo = 2;

		private readonly Mock<IChangeRequestRepository> changeRequestRepository = new();

		[Fact]
		public void FindCycles_Should_ReturnThreeStudentCycle_When_RequestsFormAChain()
		{
			// Patrick A->B, Bob B->C, Carlo C->A
			List<ChangeRequest> requests =
			[
				CreateRequest(1, studentId: 1, BlockOne, GroupA, GroupB),
				CreateRequest(2, studentId: 2, BlockOne, GroupB, GroupC),
				CreateRequest(3, studentId: 3, BlockOne, GroupC, GroupA),
			];

			IReadOnlyList<IReadOnlyList<ChangeRequest>> cycles = SwapCycleFinder.FindCycles(requests);

			IReadOnlyList<ChangeRequest> cycle = Assert.Single(cycles);
			Assert.Equal([1, 2, 3], cycle.Select(request => request.Id).ToArray());
		}

		[Fact]
		public void FindCycles_Should_ReturnNothing_When_TheChainIsNotClosed()
		{
			List<ChangeRequest> requests =
			[
				CreateRequest(1, 1, BlockOne, GroupA, GroupB),
				CreateRequest(2, 2, BlockOne, GroupB, GroupC),
				CreateRequest(3, 3, BlockOne, GroupC, GroupD),
			];

			Assert.Empty(SwapCycleFinder.FindCycles(requests));
		}

		[Fact]
		public void FindCycles_Should_NotMixBlocks_When_GroupsLookLikeACycle()
		{
			List<ChangeRequest> requests =
			[
				CreateRequest(1, 1, BlockOne, GroupA, GroupB),
				CreateRequest(2, 2, BlockOne, GroupB, GroupC),
				CreateRequest(3, 3, BlockTwo, GroupC, GroupA),
			];

			Assert.Empty(SwapCycleFinder.FindCycles(requests));
		}

		[Fact]
		public void FindCycles_Should_UseEachRequestOnce_When_TwoCyclesShareARequest()
		{
			// Requests 1, 2, 3 and 1, 4 both close a cycle through request 1: only one proposal may keep it.
			List<ChangeRequest> requests =
			[
				CreateRequest(1, 1, BlockOne, GroupA, GroupB),
				CreateRequest(2, 2, BlockOne, GroupB, GroupC),
				CreateRequest(3, 3, BlockOne, GroupC, GroupA),
				CreateRequest(4, 4, BlockOne, GroupB, GroupA),
			];

			IReadOnlyList<IReadOnlyList<ChangeRequest>> cycles = SwapCycleFinder.FindCycles(requests);

			int[] usedIds = cycles.SelectMany(cycle => cycle).Select(request => request.Id).ToArray();
			Assert.Equal(usedIds.Length, usedIds.Distinct().Count());
			Assert.Single(cycles);
		}

		[Fact]
		public async Task ApplyAsync_Should_MoveEveryAssignmentAndApproveRequests_When_CycleIsValid()
		{
			List<ChangeRequest> requests = CreateThreeStudentCycle();
			SetupRequests(requests);

			IReadOnlyList<int> movedStudentIds = await CreateService().ApplyAsync([1, 2, 3], CancellationToken.None);

			Assert.Equal(GroupB, requests[0].Assignment!.StudentGroupId);
			Assert.Equal(GroupC, requests[1].Assignment!.StudentGroupId);
			Assert.Equal(GroupA, requests[2].Assignment!.StudentGroupId);
			Assert.All(requests, request => Assert.Equal(ChangeRequestStatus.Approved, request.Status));
			Assert.Equal([1, 2, 3], movedStudentIds.ToArray());
			changeRequestRepository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
		}

		[Fact]
		public async Task ApplyAsync_Should_ChangeNothing_When_OneAssignmentIsOutdated()
		{
			List<ChangeRequest> requests = CreateThreeStudentCycle();
			requests[2].Assignment!.StudentGroupId = GroupD; // Carlo was moved by hand after the request was sent.
			SetupRequests(requests);

			await Assert.ThrowsAsync<ChangeRequestOutdatedException>(() =>
				CreateService().ApplyAsync([1, 2, 3], CancellationToken.None));

			Assert.Equal(GroupA, requests[0].Assignment!.StudentGroupId);
			Assert.Equal(GroupB, requests[1].Assignment!.StudentGroupId);
			Assert.All(requests, request => Assert.Equal(ChangeRequestStatus.Pending, request.Status));
			changeRequestRepository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
		}

		[Fact]
		public async Task ApplyAsync_Should_ChangeNothing_When_ARequestWasAlreadyDecided()
		{
			List<ChangeRequest> requests = CreateThreeStudentCycle();
			requests[1].Status = ChangeRequestStatus.Rejected;
			SetupRequests(requests);

			await Assert.ThrowsAsync<ChangeRequestAlreadyDecidedException>(() =>
				CreateService().ApplyAsync([1, 2, 3], CancellationToken.None));

			Assert.Equal(GroupA, requests[0].Assignment!.StudentGroupId);
			changeRequestRepository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
		}

		[Fact]
		public async Task ApplyAsync_Should_Refuse_When_RequestsDoNotCloseTheCycle()
		{
			List<ChangeRequest> requests =
			[
				CreateRequest(1, 1, BlockOne, GroupA, GroupB),
				CreateRequest(2, 2, BlockOne, GroupB, GroupC),
				CreateRequest(3, 3, BlockOne, GroupC, GroupD),
			];
			SetupRequests(requests);

			await Assert.ThrowsAsync<InvalidSwapProposalException>(() =>
				CreateService().ApplyAsync([1, 2, 3], CancellationToken.None));

			Assert.Equal(GroupA, requests[0].Assignment!.StudentGroupId);
			changeRequestRepository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
		}

		[Fact]
		public async Task ApplyAsync_Should_Refuse_When_ARequestIsUsedTwice()
		{
			await Assert.ThrowsAsync<InvalidSwapProposalException>(() =>
				CreateService().ApplyAsync([1, 2, 2], CancellationToken.None));

			changeRequestRepository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
		}

		[Fact]
		public async Task ApplyAsync_Should_Refuse_When_RequestsBelongToDifferentBlocks()
		{
			List<ChangeRequest> requests =
			[
				CreateRequest(1, 1, BlockOne, GroupA, GroupB),
				CreateRequest(2, 2, BlockOne, GroupB, GroupA),
				CreateRequest(3, 3, BlockTwo, GroupA, GroupB),
			];
			SetupRequests(requests);

			await Assert.ThrowsAsync<InvalidSwapProposalException>(() =>
				CreateService().ApplyAsync([1, 2, 3], CancellationToken.None));

			changeRequestRepository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
		}

		[Fact]
		public async Task ApplyAsync_Should_Refuse_When_OnlyTwoRequestsAreGiven()
		{
			List<ChangeRequest> requests =
			[
				CreateRequest(1, 1, BlockOne, GroupA, GroupB),
				CreateRequest(2, 2, BlockOne, GroupB, GroupA),
			];
			SetupRequests(requests);

			// The spec requires chains of at least three students: a direct two-student swap is refused here.
			await Assert.ThrowsAsync<InvalidSwapProposalException>(() =>
				CreateService().ApplyAsync([1, 2], CancellationToken.None));

			changeRequestRepository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
		}

		[Fact]
		public void FindCycles_Should_ReturnNothing_When_OnlyTwoRequestsFormADirectSwap()
		{
			// Alice A->B, Bob B->A: a direct two-student swap is not a cycle of three or more, so it must not be proposed.
			List<ChangeRequest> requests =
			[
				CreateRequest(1, 1, BlockOne, GroupA, GroupB),
				CreateRequest(2, 2, BlockOne, GroupB, GroupA),
			];

			Assert.Empty(SwapCycleFinder.FindCycles(requests));
		}

		[Fact]
		public async Task ApplyAsync_Should_ThrowNotFound_When_ARequestDoesNotExist()
		{
			SetupRequests([
				CreateRequest(1, 1, BlockOne, GroupA, GroupB),
				CreateRequest(2, 2, BlockOne, GroupB, GroupA),
			]);

			await Assert.ThrowsAsync<ChangeRequestNotFoundException>(() =>
				CreateService().ApplyAsync([1, 2, 99], CancellationToken.None));
		}

		[Fact]
		public async Task FindProposalsAsync_Should_ReturnProposalWithBeforeAndAfterGroups()
		{
			changeRequestRepository
				.Setup(repository => repository.GetPendingWithDetailsAsync(It.IsAny<CancellationToken>()))
				.ReturnsAsync(CreateThreeStudentCycle());

			IReadOnlyList<SwapProposal> proposals = await CreateService().FindProposalsAsync(CancellationToken.None);

			SwapProposal proposal = Assert.Single(proposals);
			Assert.Equal(3, proposal.Steps.Count);
			Assert.Equal(GroupA, proposal.Steps[0].FromGroupId);
			Assert.Equal(GroupB, proposal.Steps[0].ToGroupId);
		}

		private List<ChangeRequest> CreateThreeStudentCycle()
		{
			return
			[
				CreateRequest(1, 1, BlockOne, GroupA, GroupB),
				CreateRequest(2, 2, BlockOne, GroupB, GroupC),
				CreateRequest(3, 3, BlockOne, GroupC, GroupA),
			];
		}

		private void SetupRequests(List<ChangeRequest> requests)
		{
			changeRequestRepository
				.Setup(repository => repository.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) =>
					requests.Where(request => ids.Contains(request.Id)).ToList());
		}

		private static ChangeRequest CreateRequest(int id, int studentId, int studyBlockId, int fromGroupId, int toGroupId)
		{
			return new ChangeRequest
			{
				Id = id,
				StudentId = studentId,
				FromGroupId = fromGroupId,
				ToGroupId = toGroupId,
				Status = ChangeRequestStatus.Pending,
				Assignment = new Assignment
				{
					Id = id,
					StudentId = studentId,
					StudyBlockId = studyBlockId,
					StudentGroupId = fromGroupId,
				},
			};
		}

		private SwapService CreateService()
		{
			return new SwapService(changeRequestRepository.Object, TimeProvider.System);
		}
	}
}
