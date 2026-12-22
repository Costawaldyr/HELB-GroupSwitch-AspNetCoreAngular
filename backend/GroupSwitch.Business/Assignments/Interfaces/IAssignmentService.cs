using GroupSwitch.Data.Entities;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Assignments.Interfaces
{
	public interface IAssignmentService
	{
		Task<IReadOnlyList<Assignment>> GetByStudentAsync(int studentId, CancellationToken cancellationToken);
		Task<Assignment> UpdateAsync(int studentId, int studyBlockId, int studentGroupId, CancellationToken cancellationToken);
		Task DeleteAsync(int studentId, int studyBlockId, CancellationToken cancellationToken);
	}
}