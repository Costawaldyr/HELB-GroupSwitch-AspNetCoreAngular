using GroupSwitch.Data.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Data.Repositories.Interfaces
{
    public interface IStudyBlockRepository
    {
        Task<IReadOnlyList<StudyBlock>> GetAllAsync(CancellationToken cancellationToken);
        Task<StudyBlock?> GetByIdAsync(int id, CancellationToken cancellationToken);
        Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken);
        Task AddAsync(StudyBlock studyBlock, CancellationToken cancellationToken);
        Task SaveChangesAsync(CancellationToken cancellationToken);
        Task DeleteAsync(StudyBlock studyBlock, CancellationToken cancellationToken);
    }
}
