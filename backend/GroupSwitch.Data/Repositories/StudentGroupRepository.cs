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
	public class StudentGroupRepository : IStudentGroupRepository
	{
		private readonly GroupSwitchDbContext _context;

		public StudentGroupRepository(GroupSwitchDbContext context)
		{
			_context = context;
		}

		public async Task<IReadOnlyList<StudentGroup>> GetByStudyBlockIdAsync(int studyBlockId, CancellationToken cancellationToken)
		{
			return await _context.StudentGroups
				.AsNoTracking()
				.Include(group => group.Assignments)
				.Where(group => group.StudyBlockId == studyBlockId)
				.OrderBy(group => group.Name)
				.ToListAsync(cancellationToken);
		}

		public async Task<IReadOnlyList<StudentGroup>> GetForExportAsync(int? studyBlockId, int? studentGroupId, CancellationToken cancellationToken)
		{
			IQueryable<StudentGroup> groups = _context.StudentGroups
				.AsNoTracking()
				.Include(group => group.StudyBlock)
				.Include(group => group.Assignments)
					.ThenInclude(assignment => assignment.Student)
						.ThenInclude(student => student!.User)
				.Where(group => group.StudyBlockId != null);

			if (studyBlockId is not null)
			{
				groups = groups.Where(group => group.StudyBlockId == studyBlockId);
			}

			if (studentGroupId is not null)
			{
				groups = groups.Where(group => group.Id == studentGroupId);
			}

			return await groups
				.OrderBy(group => group.StudyBlock!.Name)
					.ThenBy(group => group.Name)
				.ToListAsync(cancellationToken);
		}

		public Task<StudentGroup?> GetByIdAsync(int id, CancellationToken cancellationToken)
		{
			return _context.StudentGroups
				.Include(group => group.Assignments)
				.FirstOrDefaultAsync(group => group.Id == id, cancellationToken);
		}

		public Task<bool> ExistsByNameInBlockAsync(int studyBlockId, string name, CancellationToken cancellationToken)
		{
			return _context.StudentGroups.AnyAsync(
				group => group.StudyBlockId == studyBlockId && group.Name == name,
				cancellationToken);
		}

		public async Task AddAsync(StudentGroup studentGroup, CancellationToken cancellationToken)
		{
			_context.StudentGroups.Add(studentGroup);
			await _context.SaveChangesAsync(cancellationToken);
		}

		public async Task SaveChangesAsync(CancellationToken cancellationToken)
		{
			await _context.SaveChangesAsync(cancellationToken);
		}

		public async Task DeleteAsync(StudentGroup studentGroup, CancellationToken cancellationToken)
		{
			_context.StudentGroups.Remove(studentGroup);
			await _context.SaveChangesAsync(cancellationToken);
		}
	}
}
