using GroupSwitch.Data.Entities;

namespace GroupSwitch.Data.Repositories.Interfaces
{
	public interface IStudentGroupRepository
	{
		Task AddAsync(StudentGroup studentGroup, CancellationToken cancellationToken);
		Task DeleteAsync(StudentGroup studentGroup, CancellationToken cancellationToken);
		Task<bool> ExistsByNameInBlockAsync(int studyBlockId, string name, CancellationToken cancellationToken);
		Task<StudentGroup?> GetByIdAsync(int id, CancellationToken cancellationToken);
		Task<IReadOnlyList<StudentGroup>> GetByStudyBlockIdAsync(int studyBlockId, CancellationToken cancellationToken);
		Task<IReadOnlyList<StudentGroup>> GetForExportAsync(int? studyBlockId, int? studentGroupId, CancellationToken cancellationToken);
		Task SaveChangesAsync(CancellationToken cancellationToken);
	}
}