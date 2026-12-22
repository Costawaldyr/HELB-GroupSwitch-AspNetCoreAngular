using GroupSwitch.Business.Timetable.Models;

namespace GroupSwitch.Business.Timetable.Interfaces
{
	public interface ITimetableCheckService
	{
		Task<RequestTimetableCheck> CheckChangeRequestAsync(int changeRequestId, CancellationToken cancellationToken);
	}
}
