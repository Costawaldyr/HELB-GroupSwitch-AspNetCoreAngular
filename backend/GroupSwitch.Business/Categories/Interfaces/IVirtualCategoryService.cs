using GroupSwitch.Business.Categories.Models;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Queries;

namespace GroupSwitch.Business.Categories.Interfaces
{
	public interface IVirtualCategoryService
	{
		Task<IReadOnlyList<VirtualCategorySummary>> GetAllAsync(CancellationToken cancellationToken);
		Task<VirtualCategory> CreateAsync(NewVirtualCategory newCategory, CancellationToken cancellationToken);
		Task<VirtualCategory> UpdateNameAsync(int id, string name, CancellationToken cancellationToken);
		Task DeleteAsync(int id, CancellationToken cancellationToken);
		Task SetStudentCategoriesAsync(int studentId, IReadOnlyList<int> categoryIds, CancellationToken cancellationToken);
	}
}
