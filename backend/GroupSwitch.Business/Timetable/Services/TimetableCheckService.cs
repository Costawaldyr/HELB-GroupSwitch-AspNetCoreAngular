using GroupSwitch.Business.Groups.Exceptions;
using GroupSwitch.Business.Requests.Exceptions;
using GroupSwitch.Business.Timetable.Interfaces;
using GroupSwitch.Business.Timetable.Models;
using GroupSwitch.Business.Timetable.Rules;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;

namespace GroupSwitch.Business.Timetable.Services
{
	// Compares the timetable of the current and requested group with the blocks the student follows elsewhere.
	public class TimetableCheckService : ITimetableCheckService
	{
		private readonly IChangeRequestRepository _changeRequestRepository;
		private readonly IAssignmentRepository _assignmentRepository;
		private readonly IStudentGroupRepository _studentGroupRepository;
		private readonly IScheduleRepository _scheduleRepository;

		public TimetableCheckService(
			IChangeRequestRepository changeRequestRepository,
			IAssignmentRepository assignmentRepository,
			IStudentGroupRepository studentGroupRepository,
			IScheduleRepository scheduleRepository)
		{
			_changeRequestRepository = changeRequestRepository;
			_assignmentRepository = assignmentRepository;
			_studentGroupRepository = studentGroupRepository;
			_scheduleRepository = scheduleRepository;
		}

		public async Task<RequestTimetableCheck> CheckChangeRequestAsync(int changeRequestId, CancellationToken cancellationToken)
		{
			ChangeRequest changeRequest = await _changeRequestRepository.GetByIdAsync(changeRequestId, cancellationToken)
				?? throw new ChangeRequestNotFoundException(changeRequestId);

			int studyBlockId = changeRequest.Assignment!.StudyBlockId;
			StudentGroup currentGroup = await FindGroupAsync(changeRequest.FromGroupId, cancellationToken);
			StudentGroup targetGroup = await FindGroupAsync(changeRequest.ToGroupId, cancellationToken);

			IReadOnlyList<OtherBlockTimetable> otherBlocks = await LoadOtherBlocksAsync(changeRequest.StudentId, studyBlockId, cancellationToken);
			IReadOnlyList<ScheduledSession> blockSessions = await _scheduleRepository.GetSessionsByBlockIdAsync(studyBlockId, cancellationToken);

			return new RequestTimetableCheck(
				changeRequestId,
				otherBlocks.Select(block => block.BlockName).ToList(),
				CheckGroup(currentGroup, blockSessions, otherBlocks),
				CheckGroup(targetGroup, blockSessions, otherBlocks));
		}

		private async Task<StudentGroup> FindGroupAsync(int groupId, CancellationToken cancellationToken)
		{
			return await _studentGroupRepository.GetByIdAsync(groupId, cancellationToken)
				?? throw new StudentGroupNotFoundException(groupId);
		}

		private static GroupTimetableCheck CheckGroup(StudentGroup group, IReadOnlyList<ScheduledSession> blockSessions, IReadOnlyList<OtherBlockTimetable> otherBlocks)
		{
			List<ScheduledSession> groupSessions = blockSessions.Where(session => session.StudentGroupId == group.Id).ToList();

			return new GroupTimetableCheck(group.Id, group.Name, TimetableOverlapRules.Check(groupSessions, otherBlocks));
		}

		// For each other block of the student: the sessions that concern the student (whole promotion or own group) and the covered weeks.
		private async Task<IReadOnlyList<OtherBlockTimetable>> LoadOtherBlocksAsync(int studentId, int requestBlockId, CancellationToken cancellationToken)
		{
			IReadOnlyList<Assignment> assignments = await _assignmentRepository.GetByStudentIdAsync(studentId, cancellationToken);
			List<OtherBlockTimetable> otherBlocks = new();

			foreach (Assignment assignment in assignments.Where(assignment => assignment.StudyBlockId != requestBlockId))
			{
				IReadOnlyList<ScheduledSession> sessions = await _scheduleRepository.GetSessionsByBlockIdAsync(assignment.StudyBlockId, cancellationToken);
				IReadOnlyList<ScheduleCoverage> coverages = await _scheduleRepository.GetCoveragesByBlockIdAsync(assignment.StudyBlockId, cancellationToken);

				otherBlocks.Add(new OtherBlockTimetable(
					assignment.StudyBlock?.Name ?? $"Block {assignment.StudyBlockId}",
					sessions.Where(session => session.StudentGroupId is null || session.StudentGroupId == assignment.StudentGroupId).ToList(),
					coverages.Select(coverage => (coverage.AcademicYear, coverage.WeekNumber)).ToHashSet()));
			}

			return otherBlocks;
		}
	}
}
