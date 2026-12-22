namespace GroupSwitch.Business.Timetable.Models
{
	// NoOverlap is only reported when every compared week is covered by validated data; missing coverage is Unknown.
	public enum TimetableCheckStatus
	{
		NoOverlap,
		Overlaps,
		Unknown,
	}

	public record SessionOverlap(
		string GroupActivity,
		DateTime GroupStart,
		DateTime GroupEnd,
		string OtherBlockName,
		string OtherActivity,
		DateTime OtherStart,
		DateTime OtherEnd);

	public record UnverifiedWeek(string BlockName, string AcademicYear, int WeekNumber);

	public record TimetableCheck(
		TimetableCheckStatus Status,
		IReadOnlyList<SessionOverlap> Overlaps,
		IReadOnlyList<UnverifiedWeek> UnverifiedWeeks,
		string Message);

	// Sessions and covered weeks of a block the student follows besides the block of the request.
	public record OtherBlockTimetable(
		string BlockName,
		IReadOnlyList<GroupSwitch.Data.Entities.ScheduledSession> Sessions,
		IReadOnlySet<(string AcademicYear, int WeekNumber)> CoveredWeeks);

	public record GroupTimetableCheck(int GroupId, string GroupName, TimetableCheck Check);

	// Result for one change request: what the move would cause (Target) next to what already exists (Current).
	public record RequestTimetableCheck(
		int ChangeRequestId,
		IReadOnlyList<string> OtherBlockNames,
		GroupTimetableCheck Current,
		GroupTimetableCheck Target);
}
