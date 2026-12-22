using GroupSwitch.Business.Timetable.Models;
using GroupSwitch.Business.Timetable.Rules;
using GroupSwitch.Business.Timetable.Services;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;
using Moq;

namespace GroupSwitch.Tests.Timetable
{
	public class TimetableCheckTests
	{
		private const string Year = "2026-2027";
		private const int RequestBlockId = 1;
		private const int OtherBlockId = 2;
		private const int CurrentGroupId = 10;
		private const int TargetGroupId = 11;
		private const int OtherGroupId = 20;

		private static readonly DateTime Monday = new(2026, 12, 7);

		[Fact]
		public void Overlap_Should_BeTrue_Only_When_IntervalsShareTime()
		{
			Assert.True(TimetableOverlapRules.Overlap(At(8), At(10), At(9), At(11)));
			Assert.True(TimetableOverlapRules.Overlap(At(8), At(12), At(9), At(10)));
			Assert.False(TimetableOverlapRules.Overlap(At(8), At(10), At(10), At(12))); // touching is not overlapping
			Assert.False(TimetableOverlapRules.Overlap(At(8), At(9), At(10), At(11)));
		}

		[Fact]
		public void Check_Should_ReportOverlap_When_GroupSessionCollidesWithAnotherBlock()
		{
			ScheduledSession groupSession = Session(1, RequestBlockId, CurrentGroupId, 1, At(9), At(11), "Maths");
			OtherBlockTimetable other = OtherBlock([Session(2, OtherBlockId, null, 1, At(10), At(12), "Physics")], weeks: [1]);

			TimetableCheck result = TimetableOverlapRules.Check([groupSession], [other]);

			Assert.Equal(TimetableCheckStatus.Overlaps, result.Status);
			SessionOverlap overlap = Assert.Single(result.Overlaps);
			Assert.Equal("Maths", overlap.GroupActivity);
			Assert.Equal("Physics", overlap.OtherActivity);
		}

		[Fact]
		public void Check_Should_ReportNoOverlap_When_AllWeeksAreCoveredAndSessionsDoNotCollide()
		{
			ScheduledSession groupSession = Session(1, RequestBlockId, CurrentGroupId, 1, At(8), At(10), "Maths");
			OtherBlockTimetable other = OtherBlock([Session(2, OtherBlockId, null, 1, At(10), At(12), "Physics")], weeks: [1]);

			TimetableCheck result = TimetableOverlapRules.Check([groupSession], [other]);

			Assert.Equal(TimetableCheckStatus.NoOverlap, result.Status);
			Assert.Empty(result.Overlaps);
		}

		[Fact]
		public void Check_Should_ReportUnknown_When_OtherBlockIsNotCoveredForTheWeek()
		{
			ScheduledSession groupSession = Session(1, RequestBlockId, CurrentGroupId, 3, At(8), At(10), "Maths");
			OtherBlockTimetable other = OtherBlock([], weeks: [1, 2]); // week 3 was never imported

			TimetableCheck result = TimetableOverlapRules.Check([groupSession], [other]);

			Assert.Equal(TimetableCheckStatus.Unknown, result.Status);
			UnverifiedWeek week = Assert.Single(result.UnverifiedWeeks);
			Assert.Equal(3, week.WeekNumber);
		}

		[Fact]
		public void Check_Should_ReportNoOverlap_When_CoveredWeekIsEmpty()
		{
			// A covered week with no session is a complete empty week, not a missing one.
			ScheduledSession groupSession = Session(1, RequestBlockId, CurrentGroupId, 2, At(8), At(10), "Maths");
			OtherBlockTimetable other = OtherBlock([], weeks: [2]);

			Assert.Equal(TimetableCheckStatus.NoOverlap, TimetableOverlapRules.Check([groupSession], [other]).Status);
		}

		[Fact]
		public void Check_Should_IgnoreCancelledSessions()
		{
			ScheduledSession groupSession = Session(1, RequestBlockId, CurrentGroupId, 1, At(9), At(11), "Maths");
			ScheduledSession cancelled = Session(2, OtherBlockId, null, 1, At(10), At(12), "Physics");
			cancelled.IsCancelled = true;

			TimetableCheck result = TimetableOverlapRules.Check([groupSession], [OtherBlock([cancelled], weeks: [1])]);

			Assert.Equal(TimetableCheckStatus.NoOverlap, result.Status);
		}

		[Fact]
		public void Check_Should_ReportUnknown_When_GroupHasNoKnownSession()
		{
			TimetableCheck result = TimetableOverlapRules.Check([], [OtherBlock([], weeks: [1])]);

			Assert.Equal(TimetableCheckStatus.Unknown, result.Status);
		}

		[Fact]
		public void Check_Should_ReportNoOverlap_When_StudentFollowsNoOtherBlock()
		{
			ScheduledSession groupSession = Session(1, RequestBlockId, CurrentGroupId, 1, At(9), At(11), "Maths");

			Assert.Equal(TimetableCheckStatus.NoOverlap, TimetableOverlapRules.Check([groupSession], []).Status);
		}

		[Fact]
		public async Task CheckChangeRequestAsync_Should_CompareCurrentAndTargetGroupsWithTheOtherBlockOfTheStudent()
		{
			Mock<IChangeRequestRepository> changeRequests = new();
			Mock<IAssignmentRepository> assignments = new();
			Mock<IStudentGroupRepository> groups = new();
			Mock<IScheduleRepository> schedule = new();

			changeRequests.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(new ChangeRequest
			{
				Id = 5,
				StudentId = 7,
				FromGroupId = CurrentGroupId,
				ToGroupId = TargetGroupId,
				Assignment = new Assignment { Id = 1, StudentId = 7, StudyBlockId = RequestBlockId, StudentGroupId = CurrentGroupId },
			});
			groups.Setup(r => r.GetByIdAsync(CurrentGroupId, It.IsAny<CancellationToken>())).ReturnsAsync(new StudentGroup { Id = CurrentGroupId, Name = "1" });
			groups.Setup(r => r.GetByIdAsync(TargetGroupId, It.IsAny<CancellationToken>())).ReturnsAsync(new StudentGroup { Id = TargetGroupId, Name = "2" });
			assignments.Setup(r => r.GetByStudentIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Assignment>
			{
				new() { StudentId = 7, StudyBlockId = RequestBlockId, StudentGroupId = CurrentGroupId },
				new() { StudentId = 7, StudyBlockId = OtherBlockId, StudentGroupId = OtherGroupId, StudyBlock = new StudyBlock { Id = OtherBlockId, Name = "IODA B2" } },
			});
			schedule.Setup(r => r.GetSessionsByBlockIdAsync(RequestBlockId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<ScheduledSession>
			{
				Session(1, RequestBlockId, CurrentGroupId, 1, At(8), At(10), "Maths"),
				Session(2, RequestBlockId, TargetGroupId, 1, At(10), At(12), "Maths"), // collides with the other block
			});
			schedule.Setup(r => r.GetSessionsByBlockIdAsync(OtherBlockId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<ScheduledSession>
			{
				Session(3, OtherBlockId, OtherGroupId, 1, At(11), At(13), "Physics"),
				Session(4, OtherBlockId, 99, 1, At(10), At(12), "Another group's course"), // not the student's group
			});
			schedule.Setup(r => r.GetCoveragesByBlockIdAsync(OtherBlockId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<ScheduleCoverage>
			{
				new() { StudyBlockId = OtherBlockId, AcademicYear = Year, WeekNumber = 1 },
			});

			TimetableCheckService service = new(changeRequests.Object, assignments.Object, groups.Object, schedule.Object);

			RequestTimetableCheck result = await service.CheckChangeRequestAsync(5, CancellationToken.None);

			Assert.Equal(["IODA B2"], result.OtherBlockNames.ToArray());
			Assert.Equal(TimetableCheckStatus.NoOverlap, result.Current.Check.Status);
			Assert.Equal(TimetableCheckStatus.Overlaps, result.Target.Check.Status);
			SessionOverlap overlap = Assert.Single(result.Target.Check.Overlaps);
			Assert.Equal("Physics", overlap.OtherActivity);
		}

		private static DateTime At(int hour) => Monday.AddHours(hour);

		private static ScheduledSession Session(int id, int blockId, int? groupId, int week, DateTime start, DateTime end, string title)
		{
			return new ScheduledSession
			{
				Id = id,
				StudyBlockId = blockId,
				StudentGroupId = groupId,
				WeekNumber = week,
				AcademicYear = Year,
				Start = start,
				End = end,
				Activity = new Activity { Title = title },
			};
		}

		private static OtherBlockTimetable OtherBlock(List<ScheduledSession> sessions, int[] weeks)
		{
			return new OtherBlockTimetable("IODA B2", sessions, weeks.Select(week => (Year, week)).ToHashSet());
		}
	}
}
