using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Queries;
using GroupSwitch.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GroupSwitch.Data.Repositories
{
	public class VirtualCategoryRepository : IVirtualCategoryRepository
	{
		private readonly GroupSwitchDbContext _context;

		public VirtualCategoryRepository(GroupSwitchDbContext context)
		{
			_context = context;
		}

		public async Task<IReadOnlyList<VirtualCategorySummary>> GetAllWithCountsAsync(CancellationToken cancellationToken)
		{
			return await _context.VirtualCategories
				.AsNoTracking()
				.OrderBy(category => category.Code)
				.Select(category => new VirtualCategorySummary(category, category.Students.Count))
				.ToListAsync(cancellationToken);
		}

		public Task<VirtualCategory?> GetByIdAsync(int id, CancellationToken cancellationToken)
		{
			return _context.VirtualCategories.FirstOrDefaultAsync(category => category.Id == id, cancellationToken);
		}

		public Task<VirtualCategory?> GetByCodeAsync(string code, CancellationToken cancellationToken)
		{
			return _context.VirtualCategories.FirstOrDefaultAsync(category => category.Code == code, cancellationToken);
		}

		public async Task<IReadOnlyList<VirtualCategory>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
		{
			return await _context.VirtualCategories
				.Where(category => ids.Contains(category.Id))
				.ToListAsync(cancellationToken);
		}

		public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken)
		{
			return _context.VirtualCategories.AnyAsync(category => category.Code == code, cancellationToken);
		}

		public Task<int> CountStudentsAsync(int id, CancellationToken cancellationToken)
		{
			return _context.VirtualCategories
				.Where(category => category.Id == id)
				.Select(category => category.Students.Count)
				.FirstOrDefaultAsync(cancellationToken);
		}

		public async Task AddAsync(VirtualCategory category, CancellationToken cancellationToken)
		{
			_context.VirtualCategories.Add(category);
			await _context.SaveChangesAsync(cancellationToken);
		}

		public async Task DeleteAsync(VirtualCategory category, CancellationToken cancellationToken)
		{
			_context.VirtualCategories.Remove(category);
			await _context.SaveChangesAsync(cancellationToken);
		}

		public async Task SaveChangesAsync(CancellationToken cancellationToken)
		{
			await _context.SaveChangesAsync(cancellationToken);
		}
	}
}
