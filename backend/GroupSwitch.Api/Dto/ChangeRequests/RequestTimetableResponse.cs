using GroupSwitch.Business.Timetable.Models;

namespace GroupSwitch.Api.Dto.ChangeRequests
{
	public record SessionOverlapResponse(
		string GroupActivity,
		DateTime GroupStart,
		DateTime GroupEnd,
		string OtherBlockName,
		string OtherActivity,
		DateTime OtherStart,
		DateTime OtherEnd);

	public record UnverifiedWeekResponse(string BlockName, string AcademicYear, int WeekNumber);

	public record TimetableCheckResponse(
		string Status,
		string Message,
		int OverlapCount,
		IReadOnlyList<SessionOverlapResponse> Overlaps,
		IReadOnlyList<UnverifiedWeekResponse> UnverifiedWeeks)
	{
		// The list is capped for display; OverlapCount keeps the real total.
		private const int MaximumListedOverlaps = 30;

		public static TimetableCheckResponse FromModel(TimetableCheck check)
		{
			return new TimetableCheckResponse(
				check.Status.ToString(),
				check.Message,
				check.Overlaps.Count,
				check.Overlaps
					.Take(MaximumListedOverlaps)
					.Select(overlap => new SessionOverlapResponse(
						overlap.GroupActivity, overlap.GroupStart, overlap.GroupEnd,
						overlap.OtherBlockName, overlap.OtherActivity, overlap.OtherStart, overlap.OtherEnd))
					.ToList(),
				check.UnverifiedWeeks
					.Select(week => new UnverifiedWeekResponse(week.BlockName, week.AcademicYear, week.WeekNumber))
					.ToList());
		}
	}

	public record GroupTimetableResponse(int GroupId, string GroupName, TimetableCheckResponse Check);

	public record RequestTimetableResponse(
		int ChangeRequestId,
		IReadOnlyList<string> OtherBlockNames,
		GroupTimetableResponse Current,
		GroupTimetableResponse Target)
	{
		public static RequestTimetableResponse FromModel(RequestTimetableCheck result)
		{
			return new RequestTimetableResponse(
				result.ChangeRequestId,
				result.OtherBlockNames,
				ToGroupResponse(result.Current),
				ToGroupResponse(result.Target));
		}

		private static GroupTimetableResponse ToGroupResponse(GroupTimetableCheck group)
		{
			return new GroupTimetableResponse(group.GroupId, group.GroupName, TimetableCheckResponse.FromModel(group.Check));
		}
	}
}
