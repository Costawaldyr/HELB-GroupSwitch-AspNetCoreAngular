using GroupSwitch.Business.Assignments.Exceptions;
using GroupSwitch.Business.Assignments.Interfaces;
using GroupSwitch.Business.Assignments.Rules;
using GroupSwitch.Business.Requests.Exceptions;
using GroupSwitch.Business.Requests.Interfaces;
using GroupSwitch.Business.Requests.Models;
using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Entities.Enums;
using GroupSwitch.Data.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GroupSwitch.Business.Groups.Exceptions;

namespace GroupSwitch.Business.Requests.Services
{
	public class ChangeRequestService : IChangeRequestService
	{
		private readonly IChangeRequestRepository _changeRequestRepository;
		private readonly IAssignmentRepository _assignmentRepository;
		private readonly IStudentGroupRepository _studentGroupRepository;
		private readonly IAssignmentService _assignmentService;
		private readonly TimeProvider _timeProvider;

		public ChangeRequestService(IChangeRequestRepository changeRequestRepository, IAssignmentRepository assignmentRepository, IStudentGroupRepository studentGroupRepository, IAssignmentService assignmentService, TimeProvider timeProvider)
		{
			_changeRequestRepository = changeRequestRepository;
			_assignmentRepository = assignmentRepository;
			_studentGroupRepository = studentGroupRepository;
			_assignmentService = assignmentService;
			_timeProvider = timeProvider;
		}

		public async Task<ChangeRequest> CreateAsync(NewChangeRequest newChangeRequest, CancellationToken cancellationToken)
		{
			Assignment assignment = await _assignmentRepository.GetByStudentAndBlockAsync(
					newChangeRequest.StudentId,
					newChangeRequest.StudyBlockId,
					cancellationToken)
				?? throw new AssignmentNotFoundException(newChangeRequest.StudentId, newChangeRequest.StudyBlockId);

			StudentGroup targetGroup = await _studentGroupRepository.GetByIdAsync(newChangeRequest.TargetGroupId, cancellationToken)
				?? throw new StudentGroupNotFoundException(newChangeRequest.TargetGroupId);

			AssignmentRules.EnsureGroupBelongsToBlock(targetGroup, newChangeRequest.StudyBlockId);

			bool hasPendingRequest = await _changeRequestRepository.ExistsPendingForBlockAsync(
				newChangeRequest.StudentId,
				newChangeRequest.StudyBlockId,
				cancellationToken);

			if (hasPendingRequest)
			{
				throw new PendingChangeRequestExistsException(newChangeRequest.StudentId, newChangeRequest.StudyBlockId);
			}

			ChangeRequest changeRequest = new()
			{
				StudentId = newChangeRequest.StudentId,
				AssignmentId = assignment.Id,
				Assignment = assignment,
				FromGroupId = assignment.StudentGroupId,
				ToGroupId = newChangeRequest.TargetGroupId,
				Reason = newChangeRequest.Reason,
				Status = ChangeRequestStatus.Pending,
				CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
			};

			await _changeRequestRepository.AddAsync(changeRequest, cancellationToken);
			await _changeRequestRepository.SaveChangesAsync(cancellationToken);

			return changeRequest;
		}

		public Task<IReadOnlyList<ChangeRequest>> GetPendingAsync(CancellationToken cancellationToken)
		{
			return _changeRequestRepository.GetByStatusAsync(ChangeRequestStatus.Pending, cancellationToken);
		}

		public async Task<ChangeRequest> GetByIdAsync(int changeRequestId, CancellationToken cancellationToken)
		{
			return await _changeRequestRepository.GetByIdAsync(changeRequestId, cancellationToken)
				?? throw new ChangeRequestNotFoundException(changeRequestId);
		}

		public Task<IReadOnlyList<ChangeRequest>> GetByStudentAsync(int studentId, CancellationToken cancellationToken)
		{
			return _changeRequestRepository.GetByStudentIdAsync(studentId, cancellationToken);
		}

		// A student only cancels their own pending request; another student's request is reported as not found.
		public async Task CancelAsync(int studentId, int changeRequestId, CancellationToken cancellationToken)
		{
			ChangeRequest changeRequest = await FindPendingAsync(changeRequestId, cancellationToken);

			if (changeRequest.StudentId != studentId)
			{
				throw new ChangeRequestNotFoundException(changeRequestId);
			}

			changeRequest.Status = ChangeRequestStatus.Cancelled;
			changeRequest.DecidedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

			await _changeRequestRepository.SaveChangesAsync(cancellationToken);
		}

		public async Task ApproveAsync(int changeRequestId, CancellationToken cancellationToken)
		{
			ChangeRequest changeRequest = await FindPendingAsync(changeRequestId, cancellationToken);

			if (changeRequest.Assignment.StudentGroupId != changeRequest.FromGroupId)
			{
				throw new ChangeRequestOutdatedException(changeRequestId);
			}

			await _assignmentService.UpdateAsync(
				changeRequest.StudentId,
				changeRequest.Assignment.StudyBlockId,
				changeRequest.ToGroupId,
				cancellationToken);

			changeRequest.Status = ChangeRequestStatus.Approved;
			changeRequest.DecidedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

			await _changeRequestRepository.SaveChangesAsync(cancellationToken);
		}

		public async Task RejectAsync(int changeRequestId, CancellationToken cancellationToken)
		{
			ChangeRequest changeRequest = await FindPendingAsync(changeRequestId, cancellationToken);

			changeRequest.Status = ChangeRequestStatus.Rejected;
			changeRequest.DecidedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

			await _changeRequestRepository.SaveChangesAsync(cancellationToken);
		}

		private async Task<ChangeRequest> FindPendingAsync(int changeRequestId, CancellationToken cancellationToken)
		{
			ChangeRequest changeRequest = await _changeRequestRepository.GetByIdAsync(changeRequestId, cancellationToken)
				?? throw new ChangeRequestNotFoundException(changeRequestId);

			if (changeRequest.Status != ChangeRequestStatus.Pending)
			{
				throw new ChangeRequestAlreadyDecidedException(changeRequestId);
			}

			return changeRequest;
		}
	}
}
