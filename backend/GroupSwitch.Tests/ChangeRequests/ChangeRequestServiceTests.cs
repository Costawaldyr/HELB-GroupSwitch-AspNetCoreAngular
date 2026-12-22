using GroupSwitch.Business.Assignments.Interfaces;
using GroupSwitch.Business.Requests.Exceptions;
using GroupSwitch.Business.Requests.Models;
using GroupSwitch.Business.Requests.Services;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Entities.Enums;
using GroupSwitch.Data.Repositories.Interfaces;
using GroupSwitch.Tests.Common;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Tests.ChangeRequests
{
	public class ChangeRequestServiceTests
	{
		private const int StudentId = 1;
		private const int StudyBlockId = 1;
		private const int CurrentGroupId = 1;
		private const int TargetGroupId = 2;
		private const int ChangeRequestId = 5;
		private const int AssignmentId = 1;
		private const string Reason = "Conflit d'horaire";

		private readonly Mock<IChangeRequestRepository> changeRequestRepository = new();
		private readonly Mock<IAssignmentRepository> assignmentRepository = new();
		private readonly Mock<IStudentGroupRepository> studentGroupRepository = new();
		private readonly Mock<IAssignmentService> assignmentService = new();

		[Fact]
		public async Task CreateAsync_Should_ThrowPendingChangeRequestExists_When_PendingRequestAlreadyExists()
		{
			Assignment assignment = new()
			{
				Id = AssignmentId,
				StudentId = StudentId,
				StudyBlockId = StudyBlockId,
				StudentGroupId = CurrentGroupId,
			};
			StudentGroup targetGroup = TestDataFactory.CreateStudentGroup(TargetGroupId, 20, 0);
			NewChangeRequest newChangeRequest = new(StudentId, StudyBlockId, TargetGroupId, Reason);

			assignmentRepository
				.Setup(repository => repository.GetByStudentAndBlockAsync(StudentId, StudyBlockId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(assignment);
			studentGroupRepository
				.Setup(repository => repository.GetByIdAsync(TargetGroupId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(targetGroup);
			changeRequestRepository
				.Setup(repository => repository.ExistsPendingForBlockAsync(StudentId, StudyBlockId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(true);

			await Assert.ThrowsAsync<PendingChangeRequestExistsException>(() =>
				CreateService().CreateAsync(newChangeRequest, CancellationToken.None));

			changeRequestRepository.Verify(
				repository => repository.AddAsync(It.IsAny<ChangeRequest>(), It.IsAny<CancellationToken>()),
				Times.Never);
		}

		[Fact]
		public async Task ApproveAsync_Should_MoveAssignmentAndMarkApproved_When_RequestIsPending()
		{
			ChangeRequest changeRequest = CreatePendingChangeRequest();

			changeRequestRepository
				.Setup(repository => repository.GetByIdAsync(ChangeRequestId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(changeRequest);

			await CreateService().ApproveAsync(ChangeRequestId, CancellationToken.None);

			assignmentService.Verify(
				service => service.UpdateAsync(StudentId, StudyBlockId, TargetGroupId, It.IsAny<CancellationToken>()),
				Times.Once);
			Assert.Equal(ChangeRequestStatus.Approved, changeRequest.Status);
		}

		[Fact]
		public async Task ApproveAsync_Should_ThrowChangeRequestAlreadyDecided_When_RequestWasRejected()
		{
			ChangeRequest changeRequest = CreatePendingChangeRequest();
			changeRequest.Status = ChangeRequestStatus.Rejected;

			changeRequestRepository
				.Setup(repository => repository.GetByIdAsync(ChangeRequestId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(changeRequest);

			await Assert.ThrowsAsync<ChangeRequestAlreadyDecidedException>(() =>
				CreateService().ApproveAsync(ChangeRequestId, CancellationToken.None));

			assignmentService.Verify(
				service => service.UpdateAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
				Times.Never);
		}

		[Fact]
		public async Task ApproveAsync_Should_ThrowOutdated_When_StudentGroupChangedAfterTheRequest()
		{
			ChangeRequest changeRequest = CreatePendingChangeRequest();
			changeRequest.Assignment!.StudentGroupId = CurrentGroupId + 100;

			changeRequestRepository
				.Setup(repository => repository.GetByIdAsync(ChangeRequestId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(changeRequest);

			await Assert.ThrowsAsync<ChangeRequestOutdatedException>(() =>
				CreateService().ApproveAsync(ChangeRequestId, CancellationToken.None));

			Assert.Equal(ChangeRequestStatus.Pending, changeRequest.Status);
			assignmentService.Verify(
				service => service.UpdateAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
				Times.Never);
		}

		[Fact]
		public async Task CancelAsync_Should_MarkCancelled_When_StudentOwnsThePendingRequest()
		{
			ChangeRequest changeRequest = CreatePendingChangeRequest();
			changeRequestRepository
				.Setup(repository => repository.GetByIdAsync(ChangeRequestId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(changeRequest);

			await CreateService().CancelAsync(StudentId, ChangeRequestId, CancellationToken.None);

			Assert.Equal(ChangeRequestStatus.Cancelled, changeRequest.Status);
			Assert.NotNull(changeRequest.DecidedAtUtc);
		}

		[Fact]
		public async Task CancelAsync_Should_ThrowNotFound_When_RequestBelongsToAnotherStudent()
		{
			ChangeRequest changeRequest = CreatePendingChangeRequest();
			changeRequestRepository
				.Setup(repository => repository.GetByIdAsync(ChangeRequestId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(changeRequest);

			await Assert.ThrowsAsync<ChangeRequestNotFoundException>(() =>
				CreateService().CancelAsync(StudentId + 1, ChangeRequestId, CancellationToken.None));

			Assert.Equal(ChangeRequestStatus.Pending, changeRequest.Status);
		}

		[Fact]
		public async Task CancelAsync_Should_ThrowAlreadyDecided_When_RequestWasApproved()
		{
			ChangeRequest changeRequest = CreatePendingChangeRequest();
			changeRequest.Status = ChangeRequestStatus.Approved;
			changeRequestRepository
				.Setup(repository => repository.GetByIdAsync(ChangeRequestId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(changeRequest);

			await Assert.ThrowsAsync<ChangeRequestAlreadyDecidedException>(() =>
				CreateService().CancelAsync(StudentId, ChangeRequestId, CancellationToken.None));
		}

		private ChangeRequestService CreateService()
		{
			return new ChangeRequestService(
				changeRequestRepository.Object,
				assignmentRepository.Object,
				studentGroupRepository.Object,
				assignmentService.Object,
				TimeProvider.System);
		}

		private static ChangeRequest CreatePendingChangeRequest()
		{
			return new ChangeRequest
			{
				Id = ChangeRequestId,
				StudentId = StudentId,
				AssignmentId = AssignmentId,
				Assignment = new Assignment
				{
					Id = AssignmentId,
					StudentId = StudentId,
					StudyBlockId = StudyBlockId,
					StudentGroupId = CurrentGroupId,
				},
				FromGroupId = CurrentGroupId,
				ToGroupId = TargetGroupId,
				Reason = Reason,
				Status = ChangeRequestStatus.Pending,
			};
		}
	}
}
