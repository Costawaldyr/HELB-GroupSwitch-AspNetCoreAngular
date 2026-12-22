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
	public interface IStudyBlockService
	{
		Task<IReadOnlyList<StudyBlock>> GetAllAsync(CancellationToken cancellationToken);

		Task<StudyBlock> GetByIdAsync(int id, CancellationToken cancellationToken);

		Task<StudyBlock> CreateAsync(NewStudyBlock newStudyBlock, CancellationToken cancellationToken);

		Task<StudyBlock> UpdateAsync(int id, NewStudyBlock update, CancellationToken cancellationToken);

		Task DeleteAsync(int id, CancellationToken cancellationToken);
	}
}
