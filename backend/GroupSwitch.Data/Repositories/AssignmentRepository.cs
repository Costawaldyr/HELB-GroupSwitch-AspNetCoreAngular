using GroupSwitch.Data;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GroupSwitch.Data.Repositories
{
	public class AssignmentRepository : IAssignmentRepository
	{
		private readonly GroupSwitchDbContext _context;

		public AssignmentRepository(GroupSwitchDbContext context)
		{
			_context = context;
		}

		public async Task<IReadOnlyList<Assignment>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken)
		{
			return await _context.Assignments
				.AsNoTracking()
				.Include(assignment => assignment.StudentGroup)
				.Include(assignment => assignment.StudyBlock)
				.Where(assignment => assignment.StudentId == studentId)
				.OrderBy(assignment => assignment.StudyBlockId)
				.ToListAsync(cancellationToken);
		}

		public async Task<Assignment?> GetByStudentAndBlockAsync(int studentId, int studyBlockId, CancellationToken cancellationToken)
		{
			return await _context.Assignments
				.Include(assignment => assignment.StudentGroup)
				.FirstOrDefaultAsync(assignment => assignment.StudentId == studentId && assignment.StudyBlockId == studyBlockId, cancellationToken);
		}

		public async Task AddAsync(Assignment assignment, CancellationToken cancellationToken)
		{
			await _context.Assignments.AddAsync(assignment, cancellationToken);
		}

		// Change requests keep a restricted link to their assignment: they leave with it, in the same save.
		public async Task DeleteWithRequestsAsync(Assignment assignment, CancellationToken cancellationToken)
		{
			List<ChangeRequest> requests = await _context.ChangeRequests
				.Where(changeRequest => changeRequest.AssignmentId == assignment.Id)
				.ToListAsync(cancellationToken);

			_context.ChangeRequests.RemoveRange(requests);
			_context.Assignments.Remove(assignment);
			await _context.SaveChangesAsync(cancellationToken);
		}

		public async Task SaveChangesAsync(CancellationToken cancellationToken)
		{
			await _context.SaveChangesAsync(cancellationToken);
		}
	}
}