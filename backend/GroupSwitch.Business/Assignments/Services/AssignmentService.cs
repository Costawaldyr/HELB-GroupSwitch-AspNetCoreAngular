using GroupSwitch.Business.Assignments.Exceptions;
using GroupSwitch.Business.Assignments.Interfaces;
using GroupSwitch.Business.Assignments.Rules;
using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GroupSwitch.Business.Groups.Exceptions;

namespace GroupSwitch.Business.Assignments.Services
{
	public class AssignmentService : IAssignmentService
	{
		private readonly IAssignmentRepository _assignmentRepository;
		private readonly IStudentRepository _studentRepository;
		private readonly IStudentGroupRepository _studentGroupRepository;

		public AssignmentService(IAssignmentRepository assignmentRepository,IStudentRepository studentRepository,IStudentGroupRepository studentGroupRepository)
		{
			_assignmentRepository = assignmentRepository;
			_studentRepository = studentRepository;
			_studentGroupRepository = studentGroupRepository;
		}

		public async Task<IReadOnlyList<Assignment>> GetByStudentAsync(int studentId, CancellationToken cancellationToken)
		{
			await EnsureStudentExistsAsync(studentId, cancellationToken);
			return await _assignmentRepository.GetByStudentIdAsync(studentId, cancellationToken);
		}

		public async Task<Assignment> UpdateAsync(int studentId, int studyBlockId, int studentGroupId, CancellationToken cancellationToken)
		{
			await EnsureStudentExistsAsync(studentId, cancellationToken);
			StudentGroup studentGroup = await GetGroupAsync(studentGroupId, cancellationToken);

			AssignmentRules.EnsureGroupBelongsToBlock(studentGroup, studyBlockId);

			Assignment? existingAssignment = await _assignmentRepository.GetByStudentAndBlockAsync(studentId, studyBlockId, cancellationToken);

			if (existingAssignment is not null && existingAssignment.StudentGroupId == studentGroupId)
			{
				return existingAssignment;
			}

			AssignmentRules.EnsureGroupHasRoom(studentGroup);

			if (existingAssignment is null)
			{
				return await CreateAssignmentAsync(studentId, studyBlockId, studentGroup, cancellationToken);
			}

			return await MoveAssignmentAsync(existingAssignment, studentGroup, cancellationToken);
		}

		// Lets the coordinator fix a wrong block; the student's assignments in other blocks are untouched.
		public async Task DeleteAsync(int studentId, int studyBlockId, CancellationToken cancellationToken)
		{
			await EnsureStudentExistsAsync(studentId, cancellationToken);

			Assignment assignment = await _assignmentRepository.GetByStudentAndBlockAsync(studentId, studyBlockId, cancellationToken)
				?? throw new AssignmentNotFoundException(studentId, studyBlockId);

			await _assignmentRepository.DeleteWithRequestsAsync(assignment, cancellationToken);
		}

		private async Task EnsureStudentExistsAsync(int studentId, CancellationToken cancellationToken)
		{
			Student? student = await _studentRepository.GetByIdAsync(studentId, cancellationToken);
			if (student is null)
			{
				throw new StudentNotFoundException(studentId);
			}
		}

		private async Task<StudentGroup> GetGroupAsync(int studentGroupId, CancellationToken cancellationToken)
		{
			StudentGroup? studentGroup = await _studentGroupRepository.GetByIdAsync(studentGroupId, cancellationToken);
			if (studentGroup is null)
			{
				throw new StudentGroupNotFoundException(studentGroupId);
			}

			return studentGroup;
		}

		private async Task<Assignment> CreateAssignmentAsync(int studentId, int studyBlockId, StudentGroup studentGroup, CancellationToken cancellationToken)
		{
			Assignment assignment = new Assignment
			{
				StudentId = studentId,
				StudyBlockId = studyBlockId,
				StudentGroupId = studentGroup.Id,
				StudentGroup = studentGroup
			};

			await _assignmentRepository.AddAsync(assignment, cancellationToken);
			await _assignmentRepository.SaveChangesAsync(cancellationToken);
			return assignment;
		}

		private async Task<Assignment> MoveAssignmentAsync(Assignment assignment, StudentGroup studentGroup, CancellationToken cancellationToken)
		{
			assignment.StudentGroupId = studentGroup.Id;
			assignment.StudentGroup = studentGroup;

			await _assignmentRepository.SaveChangesAsync(cancellationToken);
			return assignment;
		}
	}
}