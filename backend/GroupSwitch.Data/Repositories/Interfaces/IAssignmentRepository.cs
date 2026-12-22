using GroupSwitch.Data.Entities;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GroupSwitch.Data.Repositories.Interfaces
{
	public interface IAssignmentRepository
	{
		Task<IReadOnlyList<Assignment>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken);
		Task<Assignment?> GetByStudentAndBlockAsync(int studentId, int studyBlockId, CancellationToken cancellationToken);
		Task AddAsync(Assignment assignment, CancellationToken cancellationToken);
		Task DeleteWithRequestsAsync(Assignment assignment, CancellationToken cancellationToken);
		Task SaveChangesAsync(CancellationToken cancellationToken);
	}
}