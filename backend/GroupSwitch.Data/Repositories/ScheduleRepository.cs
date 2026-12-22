using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GroupSwitch.Data.Repositories
{
    public class ScheduleRepository : IScheduleRepository
    {
        private const string SessionOfAnotherWeekMessage = "A session belongs to another week than the replaced week.";
        private const string SessionWithoutActivityMessage = "A session has no activity.";

        private readonly GroupSwitchDbContext _dbContext;

        public ScheduleRepository(GroupSwitchDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<int> ReplaceWeekAsync(
            string blockName,
            string academicYear,
            int week,
            IEnumerable<ScheduledSession> sessions,
            int importRunId,
            DateTime retrievedAtUtc,
            CancellationToken cancellationToken = default)
        {
            var newSessions = sessions.ToList();

            if (newSessions.Any(session => session.WeekNumber != week))
            {
                throw new ArgumentException(SessionOfAnotherWeekMessage);
            }

            if (newSessions.Any(session => session.Activity is null))
            {
                throw new ArgumentException(SessionWithoutActivityMessage);
            }

            try
            {
                return await ReplaceInTransactionAsync(blockName, academicYear, week, newSessions, importRunId, retrievedAtUtc, cancellationToken);
            }
            catch
            {
                _dbContext.ChangeTracker.Clear();
                throw;
            }
        }

        private async Task<int> ReplaceInTransactionAsync(
            string blockName,
            string academicYear,
            int week,
            List<ScheduledSession> newSessions,
            int importRunId,
            DateTime retrievedAtUtc,
            CancellationToken cancellationToken)
        {
            using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            var block = await FindOrCreateBlockAsync(blockName, cancellationToken);
            var groups = await LoadGroupsByNameAsync(block, cancellationToken);
            var activities = await LoadActivitiesByTitleAsync(cancellationToken);

            await _dbContext.ScheduledSessions
                .Where(session => session.StudyBlockId == block.Id
                    && session.AcademicYear == academicYear
                    && session.WeekNumber == week)
                .ExecuteDeleteAsync(cancellationToken);

            foreach (var session in newSessions)
            {
                session.Activity = ActivityFor(TitleOf(session), activities);
                session.StudentGroup = GroupFor(block, session.StudentGroup, groups);
                session.StudyBlock = block;
                session.AcademicYear = academicYear;
            }

            _dbContext.ScheduledSessions.AddRange(newSessions);
            await SaveCoverageAsync(block, academicYear, week, newSessions.Count, importRunId, retrievedAtUtc, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return newSessions.Count;
        }

        public Task<bool> HasBlockAsync(string blockName, CancellationToken cancellationToken = default)
        {
            return _dbContext.StudyBlocks.AnyAsync(block => block.Name == blockName, cancellationToken);
        }

        public Task<bool> IsBlockAssignedToUserAsync(Guid userId, string blockName, CancellationToken cancellationToken = default)
        {
            return _dbContext.Assignments.AnyAsync(
                assignment => assignment.Student!.UserId == userId && assignment.StudyBlock!.Name == blockName,
                cancellationToken);
        }

        public async Task<IReadOnlyList<ScheduledSession>> GetSessionsAsync(
            string blockName,
            string academicYear,
            int firstWeek,
            int lastWeek,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.ScheduledSessions
                .Where(session => session.StudyBlock!.Name == blockName
                    && session.AcademicYear == academicYear
                    && session.WeekNumber >= firstWeek
                    && session.WeekNumber <= lastWeek)
                .Include(session => session.Activity)
                .Include(session => session.StudentGroup)
                .OrderBy(session => session.Start)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<ScheduledSession>> GetSessionsByBlockIdAsync(int studyBlockId, CancellationToken cancellationToken = default)
        {
            return await _dbContext.ScheduledSessions
                .Where(session => session.StudyBlockId == studyBlockId)
                .Include(session => session.Activity)
                .OrderBy(session => session.Start)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<ScheduleCoverage>> GetCoveragesByBlockIdAsync(int studyBlockId, CancellationToken cancellationToken = default)
        {
            return await _dbContext.ScheduleCoverages
                .Where(coverage => coverage.StudyBlockId == studyBlockId)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<ScheduleCoverage>> GetCoveragesAsync(
            string blockName,
            string academicYear,
            int firstWeek,
            int lastWeek,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.ScheduleCoverages
                .Where(coverage => coverage.StudyBlock!.Name == blockName
                    && coverage.AcademicYear == academicYear
                    && coverage.WeekNumber >= firstWeek
                    && coverage.WeekNumber <= lastWeek)
                .OrderBy(coverage => coverage.WeekNumber)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        private async Task SaveCoverageAsync(
            StudyBlock block,
            string academicYear,
            int week,
            int sessionCount,
            int importRunId,
            DateTime retrievedAtUtc,
            CancellationToken cancellationToken)
        {
            var coverage = await _dbContext.ScheduleCoverages
                .FirstOrDefaultAsync(existing => existing.StudyBlockId == block.Id
                    && existing.AcademicYear == academicYear
                    && existing.WeekNumber == week, cancellationToken);

            if (coverage is null)
            {
                coverage = new ScheduleCoverage
                {
                    StudyBlock = block,
                    AcademicYear = academicYear,
                    WeekNumber = week
                };
                _dbContext.ScheduleCoverages.Add(coverage);
            }

            coverage.LastVerifiedAtUtc = retrievedAtUtc;
            coverage.SessionCount = sessionCount;
            coverage.LastImportRunId = importRunId;
        }

        private async Task<StudyBlock> FindOrCreateBlockAsync(string blockName, CancellationToken cancellationToken)
        {
            var existing = await _dbContext.StudyBlocks
                .FirstOrDefaultAsync(block => block.Name == blockName, cancellationToken);

            if (existing is not null)
            {
                return existing;
            }

            var created = new StudyBlock { Name = blockName };
            _dbContext.StudyBlocks.Add(created);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return created;
        }

        private async Task<Dictionary<string, StudentGroup>> LoadGroupsByNameAsync(StudyBlock block, CancellationToken cancellationToken)
        {
            var groups = await _dbContext.StudentGroups
                .Where(group => group.StudyBlockId == block.Id)
                .ToListAsync(cancellationToken);

            return groups.ToDictionary(group => group.Name, StringComparer.OrdinalIgnoreCase);
        }

        // The builder only knows the sub-group name; here it becomes the real group of the block (created when new).
        private StudentGroup? GroupFor(StudyBlock block, StudentGroup? parsedGroup, Dictionary<string, StudentGroup> groups)
        {
            if (parsedGroup is null)
            {
                return null;
            }

            if (!groups.TryGetValue(parsedGroup.Name, out var group))
            {
                group = new StudentGroup { Name = parsedGroup.Name, StudyBlock = block };
                groups[parsedGroup.Name] = group;
            }

            return group;
        }

        private async Task<Dictionary<string, Activity>> LoadActivitiesByTitleAsync(CancellationToken cancellationToken)
        {
            var activities = await _dbContext.Activities.ToListAsync(cancellationToken);

            return activities.ToDictionary(activity => activity.Title, StringComparer.OrdinalIgnoreCase);
        }

        private string TitleOf(ScheduledSession session)
        {
            if (session.Activity is null)
            {
                throw new ArgumentException(SessionWithoutActivityMessage);
            }

            return session.Activity.Title;
        }

        private Activity ActivityFor(string title, Dictionary<string, Activity> activities)
        {
            if (!activities.TryGetValue(title, out var activity))
            {
                activity = new Activity { Title = title };
                activities[title] = activity;
            }

            return activity;
        }
    }
}
