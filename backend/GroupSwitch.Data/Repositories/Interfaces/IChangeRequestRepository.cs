using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Entities.Enums;

namespace GroupSwitch.Data.Repositories.Interfaces;

public interface IChangeRequestRepository
{
	Task<ChangeRequest?> GetByIdAsync(int changeRequestId, CancellationToken cancellationToken);
	Task<IReadOnlyList<ChangeRequest>> GetByStatusAsync(ChangeRequestStatus status, CancellationToken cancellationToken);
	Task<IReadOnlyList<ChangeRequest>> GetPendingWithDetailsAsync(CancellationToken cancellationToken);
	Task<IReadOnlyList<ChangeRequest>> GetByIdsAsync(IReadOnlyCollection<int> changeRequestIds, CancellationToken cancellationToken);
	Task<IReadOnlyList<ChangeRequest>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken);
	Task<bool> ExistsPendingForBlockAsync(int studentId, int studyBlockId, CancellationToken cancellationToken);
	Task AddAsync(ChangeRequest changeRequest, CancellationToken cancellationToken);
	Task SaveChangesAsync(CancellationToken cancellationToken);
}