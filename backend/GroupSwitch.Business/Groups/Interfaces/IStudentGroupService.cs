using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GroupSwitch.Business.Groups.Models;

namespace GroupSwitch.Business.Groups.Interfaces
{
	public interface IStudentGroupService
	{
		Task<IReadOnlyList<StudentGroup>> GetByStudyBlockAsync(int studyBlockId, CancellationToken cancellationToken);

		Task<StudentGroup> GetByIdAsync(int id, CancellationToken cancellationToken);

		Task<StudentGroup> CreateAsync(NewStudentGroup newGroup, CancellationToken cancellationToken);

		Task<StudentGroup> UpdateAsync(int id, StudentGroupUpdate update, CancellationToken cancellationToken);

		Task DeleteAsync(int id, CancellationToken cancellationToken);
	}
}
