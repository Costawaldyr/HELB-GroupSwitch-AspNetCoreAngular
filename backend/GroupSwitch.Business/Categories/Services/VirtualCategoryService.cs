using GroupSwitch.Business.Categories.Exceptions;
using GroupSwitch.Business.Categories.Interfaces;
using GroupSwitch.Business.Categories.Models;
using GroupSwitch.Business.Common.Guards;
using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Queries;
using GroupSwitch.Data.Repositories.Interfaces;

namespace GroupSwitch.Business.Categories.Services
{
	public class VirtualCategoryService : IVirtualCategoryService
	{
		private const string CodeField = "code";

		private readonly IVirtualCategoryRepository _categoryRepository;
		private readonly IStudentRepository _studentRepository;

		public VirtualCategoryService(IVirtualCategoryRepository categoryRepository, IStudentRepository studentRepository)
		{
			_categoryRepository = categoryRepository;
			_studentRepository = studentRepository;
		}

		public Task<IReadOnlyList<VirtualCategorySummary>> GetAllAsync(CancellationToken cancellationToken)
		{
			return _categoryRepository.GetAllWithCountsAsync(cancellationToken);
		}

		public async Task<VirtualCategory> CreateAsync(NewVirtualCategory newCategory, CancellationToken cancellationToken)
		{
			string code = newCategory.Code.Trim();

			UniqueCheck codeCheck = new UniqueCheck(CodeField, code, _categoryRepository.ExistsByCodeAsync);
			await UniqueValueGuard.EnsureAllAreFreeAsync([codeCheck], cancellationToken);

			VirtualCategory category = new VirtualCategory { Code = code, Name = newCategory.Name.Trim() };
			await _categoryRepository.AddAsync(category, cancellationToken);
			return category;
		}

		// The code is the key used by the CSV import, so only the display name can change.
		public async Task<VirtualCategory> UpdateNameAsync(int id, string name, CancellationToken cancellationToken)
		{
			VirtualCategory category = await GetByIdAsync(id, cancellationToken);

			category.Name = name.Trim();
			await _categoryRepository.SaveChangesAsync(cancellationToken);
			return category;
		}

		public async Task DeleteAsync(int id, CancellationToken cancellationToken)
		{
			VirtualCategory category = await GetByIdAsync(id, cancellationToken);

			int studentCount = await _categoryRepository.CountStudentsAsync(id, cancellationToken);
			if (studentCount > 0)
			{
				throw new VirtualCategoryInUseException(id, studentCount);
			}

			await _categoryRepository.DeleteAsync(category, cancellationToken);
		}

		// Replaces the categories of one student; the student's assignments are not touched.
		public async Task SetStudentCategoriesAsync(int studentId, IReadOnlyList<int> categoryIds, CancellationToken cancellationToken)
		{
			Student student = await _studentRepository.GetByIdAsync(studentId, cancellationToken)
				?? throw new StudentNotFoundException(studentId);

			List<int> distinctIds = categoryIds.Distinct().ToList();
			IReadOnlyList<VirtualCategory> categories = await _categoryRepository.GetByIdsAsync(distinctIds, cancellationToken);

			int? missingId = distinctIds.Cast<int?>().FirstOrDefault(id => categories.All(category => category.Id != id));
			if (missingId is not null)
			{
				throw new VirtualCategoryNotFoundException(missingId.Value);
			}

			student.VirtualCategories.Clear();
			student.VirtualCategories.AddRange(categories);

			await _studentRepository.SaveChangesAsync(cancellationToken);
		}

		private async Task<VirtualCategory> GetByIdAsync(int id, CancellationToken cancellationToken)
		{
			return await _categoryRepository.GetByIdAsync(id, cancellationToken)
				?? throw new VirtualCategoryNotFoundException(id);
		}
	}
}
