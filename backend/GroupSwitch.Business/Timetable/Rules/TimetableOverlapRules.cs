using GroupSwitch.Business.Timetable.Models;
using GroupSwitch.Data.Entities;

namespace GroupSwitch.Business.Timetable.Rules
{
	// Deterministic overlap detection over validated Hyperplanning data. The AI never takes part in it.
	public static class TimetableOverlapRules
	{
		public static bool Overlap(DateTime firstStart, DateTime firstEnd, DateTime secondStart, DateTime secondEnd)
		{
			return firstStart < secondEnd && secondStart < firstEnd;
		}

		// groupSessions: the sessions that only concern the evaluated group (the whole-promotion ones are the same for every group).
		public static TimetableCheck Check(IReadOnlyList<ScheduledSession> groupSessions, IReadOnlyList<OtherBlockTimetable> otherBlocks)
		{
			List<ScheduledSession> activeSessions = groupSessions.Where(session => !session.IsCancelled).ToList();

			if (otherBlocks.Count == 0)
			{
				return new TimetableCheck(TimetableCheckStatus.NoOverlap, [], [], "The student has no assignment in another block.");
			}

			if (activeSessions.Count == 0)
			{
				return new TimetableCheck(TimetableCheckStatus.Unknown, [], [], "No timetable session is known for this group.");
			}

			List<SessionOverlap> overlaps = new();
			HashSet<UnverifiedWeek> unverifiedWeeks = new();

			foreach (ScheduledSession groupSession in activeSessions)
			{
				foreach (OtherBlockTimetable otherBlock in otherBlocks)
				{
					string academicYear = groupSession.AcademicYear ?? string.Empty;

					if (!otherBlock.CoveredWeeks.Contains((academicYear, groupSession.WeekNumber)))
					{
						unverifiedWeeks.Add(new UnverifiedWeek(otherBlock.BlockName, academicYear, groupSession.WeekNumber));
						continue;
					}

					overlaps.AddRange(FindOverlaps(groupSession, otherBlock));
				}
			}

			return BuildResult(overlaps, unverifiedWeeks);
		}

		private static IEnumerable<SessionOverlap> FindOverlaps(ScheduledSession groupSession, OtherBlockTimetable otherBlock)
		{
			return otherBlock.Sessions
				.Where(other => !other.IsCancelled && Overlap(groupSession.Start, groupSession.End, other.Start, other.End))
				.Select(other => new SessionOverlap(
					groupSession.Activity?.Title ?? string.Empty,
					groupSession.Start,
					groupSession.End,
					otherBlock.BlockName,
					other.Activity?.Title ?? string.Empty,
					other.Start,
					other.End));
		}

		private static TimetableCheck BuildResult(List<SessionOverlap> overlaps, HashSet<UnverifiedWeek> unverifiedWeeks)
		{
			List<SessionOverlap> orderedOverlaps = overlaps.OrderBy(overlap => overlap.GroupStart).ToList();
			List<UnverifiedWeek> orderedWeeks = unverifiedWeeks.OrderBy(week => week.WeekNumber).ThenBy(week => week.BlockName).ToList();

			if (orderedOverlaps.Count > 0)
			{
				return new TimetableCheck(TimetableCheckStatus.Overlaps, orderedOverlaps, orderedWeeks, $"{orderedOverlaps.Count} overlapping session(s) found.");
			}

			if (orderedWeeks.Count > 0)
			{
				return new TimetableCheck(TimetableCheckStatus.Unknown, orderedOverlaps, orderedWeeks, $"Unknown: the timetable of another block is not verified for {orderedWeeks.Count} week(s).");
			}

			return new TimetableCheck(TimetableCheckStatus.NoOverlap, orderedOverlaps, orderedWeeks, "No overlap found over the covered weeks.");
		}
	}
}
