using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Entities.Enums;
using GroupSwitch.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GroupSwitch.Data.Repositories;

public class ChangeRequestRepository : IChangeRequestRepository
{
	private readonly GroupSwitchDbContext _dbContext;

	public ChangeRequestRepository(GroupSwitchDbContext dbContext)
	{
		this._dbContext = dbContext;
	}

	public async Task<ChangeRequest?> GetByIdAsync(int changeRequestId, CancellationToken cancellationToken)
	{
		return await _dbContext.ChangeRequests
			.Include(changeRequest => changeRequest.Assignment)
			.FirstOrDefaultAsync(changeRequest => changeRequest.Id == changeRequestId, cancellationToken);
	}

	public async Task<IReadOnlyList<ChangeRequest>> GetByStatusAsync(ChangeRequestStatus status, CancellationToken cancellationToken)
	{
		return await _dbContext.ChangeRequests
			.AsNoTracking()
			.Include(changeRequest => changeRequest.Assignment)
			.Where(changeRequest => changeRequest.Status == status)
			.OrderBy(changeRequest => changeRequest.CreatedAtUtc)
			.ToListAsync(cancellationToken);
	}

	// Read-only list with the names needed to display swap proposals.
	public async Task<IReadOnlyList<ChangeRequest>> GetPendingWithDetailsAsync(CancellationToken cancellationToken)
	{
		return await _dbContext.ChangeRequests
			.AsNoTracking()
			.Include(changeRequest => changeRequest.Assignment).ThenInclude(assignment => assignment!.StudyBlock)
			.Include(changeRequest => changeRequest.Student).ThenInclude(student => student!.User)
			.Include(changeRequest => changeRequest.FromGroup)
			.Include(changeRequest => changeRequest.ToGroup)
			.Where(changeRequest => changeRequest.Status == ChangeRequestStatus.Pending)
			.OrderBy(changeRequest => changeRequest.CreatedAtUtc)
			.ToListAsync(cancellationToken);
	}

	// Tracked entities: the caller changes them and saves everything with one SaveChangesAsync.
	public async Task<IReadOnlyList<ChangeRequest>> GetByIdsAsync(IReadOnlyCollection<int> changeRequestIds, CancellationToken cancellationToken)
	{
		return await _dbContext.ChangeRequests
			.Include(changeRequest => changeRequest.Assignment)
			.Where(changeRequest => changeRequestIds.Contains(changeRequest.Id))
			.ToListAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<ChangeRequest>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken)
	{
		return await _dbContext.ChangeRequests
			.AsNoTracking()
			.Include(changeRequest => changeRequest.Assignment)
			.Where(changeRequest => changeRequest.StudentId == studentId)
			.OrderByDescending(changeRequest => changeRequest.CreatedAtUtc)
			.ToListAsync(cancellationToken);
	}

	public Task<bool> ExistsPendingForBlockAsync(int studentId, int studyBlockId, CancellationToken cancellationToken)
	{
		return _dbContext.ChangeRequests.AnyAsync(
			changeRequest => changeRequest.StudentId == studentId
				&& changeRequest.Status == ChangeRequestStatus.Pending
				&& changeRequest.Assignment.StudyBlockId == studyBlockId,
			cancellationToken);
	}

	public async Task AddAsync(ChangeRequest changeRequest, CancellationToken cancellationToken)
	{
		await _dbContext.ChangeRequests.AddAsync(changeRequest, cancellationToken);
	}

	public async Task SaveChangesAsync(CancellationToken cancellationToken)
	{
		await _dbContext.SaveChangesAsync(cancellationToken);
	}
}