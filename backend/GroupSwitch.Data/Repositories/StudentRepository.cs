using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Queries;
using GroupSwitch.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Data.Repositories
{
	public class StudentRepository : IStudentRepository
	{
		private readonly GroupSwitchDbContext _context;

		public StudentRepository(GroupSwitchDbContext context)
		{
			_context = context;
		}

		public async Task<PagedResult<Student>> GetPageAsync(StudentFilter filter, PageRequest page, CancellationToken cancellationToken)
		{
			IQueryable<Student> query = _context.Students.AsNoTracking();

			foreach (var condition in StudentFilterConditions.From(filter))
			{
				query = query.Where(condition);
			}

			var totalCount = await query.CountAsync(cancellationToken);

			var students = await query
				.Include(student => student.User)
				.Include(student => student.Assignments).ThenInclude(assignment => assignment.StudentGroup)
				.Include(student => student.Assignments).ThenInclude(assignment => assignment.StudyBlock)
				.Include(student => student.VirtualCategories)
				.OrderBy(student => student.User!.LastName)
				.ThenBy(student => student.User!.FirstName)
				.Skip(page.Skip)
				.Take(page.Size)
				.AsSplitQuery()
				.ToListAsync(cancellationToken);

			return new PagedResult<Student>(students, totalCount);
		}

		public Task<Student?> GetByIdAsync(int id, CancellationToken cancellationToken)
		{
			return _context.Students
				.Include(student => student.User)
				.Include(student => student.Assignments).ThenInclude(assignment => assignment.StudentGroup)
				.Include(student => student.Assignments).ThenInclude(assignment => assignment.StudyBlock)
				.Include(student => student.VirtualCategories)
				.AsSplitQuery()
				.FirstOrDefaultAsync(student => student.Id == id, cancellationToken);
		}

		public Task<Student?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken)
		{
			return _context.Students
				.AsNoTracking()
				.Include(student => student.User)
				.FirstOrDefaultAsync(student => student.UserId == userId, cancellationToken);
		}

		public Task<Student?> GetByStudentNumberAsync(string studentNumber, CancellationToken cancellationToken)
		{
			return _context.Students.FirstOrDefaultAsync(student => student.StudentNumber == studentNumber, cancellationToken);
		}

		public Task<bool> ExistsByStudentNumberAsync(string studentNumber, CancellationToken cancellationToken)
		{
			return _context.Students.AnyAsync(student => student.StudentNumber == studentNumber, cancellationToken);
		}

		public async Task AddAsync(Student student, CancellationToken cancellationToken)
		{
			_context.Students.Add(student);
			await _context.SaveChangesAsync(cancellationToken);
		}

		public Task SaveChangesAsync(CancellationToken cancellationToken)
		{
			return _context.SaveChangesAsync(cancellationToken);
		}

		public async Task DeleteAsync(Student student, CancellationToken cancellationToken)
		{
			_context.Students.Remove(student);
			if (student.User is not null)
			{
				_context.Users.Remove(student.User);
			}

			await _context.SaveChangesAsync(cancellationToken);
		}

		public async Task<IReadOnlyList<Student>> GetWithoutAssignmentsAsync(CancellationToken cancellationToken)
		{
			return await _context.Students
				.AsNoTracking()
				.Include(student => student.User)
				.Include(student => student.VirtualCategories)
				.Where(student => !student.Assignments.Any())
				.OrderBy(student => student.Id)
				.ToListAsync(cancellationToken);
		}
	}
}
