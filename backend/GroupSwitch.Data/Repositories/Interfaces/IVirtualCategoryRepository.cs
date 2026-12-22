using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Queries;

namespace GroupSwitch.Data.Repositories.Interfaces
{
	public interface IVirtualCategoryRepository
	{
		Task<IReadOnlyList<VirtualCategorySummary>> GetAllWithCountsAsync(CancellationToken cancellationToken);
		Task<VirtualCategory?> GetByIdAsync(int id, CancellationToken cancellationToken);
		Task<VirtualCategory?> GetByCodeAsync(string code, CancellationToken cancellationToken);
		Task<IReadOnlyList<VirtualCategory>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken);
		Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken);
		Task<int> CountStudentsAsync(int id, CancellationToken cancellationToken);
		Task AddAsync(VirtualCategory category, CancellationToken cancellationToken);
		Task DeleteAsync(VirtualCategory category, CancellationToken cancellationToken);
		Task SaveChangesAsync(CancellationToken cancellationToken);
	}
}
