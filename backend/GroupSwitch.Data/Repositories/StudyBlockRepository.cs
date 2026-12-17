using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Data.Repositories
{
    public class StudyBlockRepository : IStudyBlockRepository
    {
        private readonly GroupSwitchDbContext _context;

        public StudyBlockRepository(GroupSwitchDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<StudyBlock>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await _context.StudyBlocks
                .AsNoTracking()
                .OrderBy(block => block.Name)
                .ToListAsync(cancellationToken);
        }

        public Task<StudyBlock?> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            return _context.StudyBlocks
                .Include(block => block.Groups)
                .FirstOrDefaultAsync(block => block.Id == id, cancellationToken);
        }

        public Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken)
        {
            return _context.StudyBlocks.AnyAsync(block => block.Name == name, cancellationToken);
        }

        public async Task AddAsync(StudyBlock studyBlock, CancellationToken cancellationToken)
        {
            _context.StudyBlocks.Add(studyBlock);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteAsync(StudyBlock studyBlock, CancellationToken cancellationToken)
        {
            _context.StudyBlocks.Remove(studyBlock);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}

