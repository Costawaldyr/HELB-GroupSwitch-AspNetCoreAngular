using GroupSwitch.Data.Entities;

namespace GroupSwitch.Data.Repositories.Interfaces
{
    public interface IScheduleRepository
    {
        // blockName is the Hyperplanning promotion (IODA B1, ES B2...), stored as a study block.
        Task<int> ReplaceWeekAsync(
            string blockName,
            string academicYear,
            int week,
            IEnumerable<ScheduledSession> sessions,
            int importRunId,
            DateTime retrievedAtUtc,
            CancellationToken cancellationToken = default);

        Task<bool> HasBlockAsync(string blockName, CancellationToken cancellationToken = default);

        Task<bool> IsBlockAssignedToUserAsync(Guid userId, string blockName, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ScheduledSession>> GetSessionsAsync(
            string blockName,
            string academicYear,
            int firstWeek,
            int lastWeek,
            CancellationToken cancellationToken = default);

        // All imported sessions / coverage rows of one study block, whatever the academic year and week.
        Task<IReadOnlyList<ScheduledSession>> GetSessionsByBlockIdAsync(int studyBlockId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ScheduleCoverage>> GetCoveragesByBlockIdAsync(int studyBlockId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ScheduleCoverage>> GetCoveragesAsync(
            string blockName,
            string academicYear,
            int firstWeek,
            int lastWeek,
            CancellationToken cancellationToken = default);
    }
}
