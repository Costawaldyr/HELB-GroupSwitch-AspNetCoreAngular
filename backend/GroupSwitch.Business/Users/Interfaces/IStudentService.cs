using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Queries;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Users.Interfaces
{
	public interface IStudentService
	{
		Task<PagedResult<Student>> GetPageAsync(StudentFilter filter, PageRequest page, CancellationToken cancellationToken);
		Task<Student> GetByIdAsync(int id, CancellationToken cancellationToken);
		Task<Student> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken);
		Task<Student> CreateAsync(NewStudent newStudent, CancellationToken cancellationToken);
		Task<Student> UpdateAsync(int id, StudentUpdate update, CancellationToken cancellationToken);
		Task DeleteAsync(int id, CancellationToken cancellationToken);
	}
}
