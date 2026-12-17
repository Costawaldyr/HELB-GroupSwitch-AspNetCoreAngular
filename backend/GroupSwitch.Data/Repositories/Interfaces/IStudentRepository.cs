using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Queries;

namespace GroupSwitch.Data.Repositories.Interfaces
{
	public interface IStudentRepository
	{
		Task AddAsync(Student student, CancellationToken cancellationToken);
		Task DeleteAsync(Student student, CancellationToken cancellationToken);
		Task<bool> ExistsByStudentNumberAsync(string studentNumber, CancellationToken cancellationToken);
		Task<Student?> GetByIdAsync(int id, CancellationToken cancellationToken);
		Task<PagedResult<Student>> GetPageAsync(StudentFilter filter, PageRequest page, CancellationToken cancellationToken);
		Task SaveChangesAsync(CancellationToken cancellationToken);
	}
}