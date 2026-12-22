using GroupSwitch.Business.Assignments.Rules;
using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Business.Common.Guards;
using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Entities.Enums;
using GroupSwitch.Data.Queries;
using GroupSwitch.Data.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using System.Collections.Generic;
using GroupSwitch.Business.Groups.Exceptions;

namespace GroupSwitch.Business.Users.Services
{
	public class StudentService : IStudentService
	{
		private const string StudentNumberField = "student number";
		private const string UsernameField = "username";
		private const string EmailField = "email";
		private const string StudyBlockField = "study block";


		private readonly IStudentRepository _studentRepository;
		private readonly IUserRepository _userRepository;
		private readonly IStudentGroupRepository _studentGroupRepository;
		private readonly IPasswordHasher<User> _passwordHasher;

		public StudentService(IStudentRepository studentRepository, IUserRepository userRepository, IStudentGroupRepository studentGroupRepository, IPasswordHasher<User> passwordHasher)
		{
			_studentRepository = studentRepository;
			_userRepository = userRepository;
			_studentGroupRepository = studentGroupRepository;
			_passwordHasher = passwordHasher;
		}

		public Task<PagedResult<Student>> GetPageAsync(StudentFilter filter, PageRequest page, CancellationToken cancellationToken)
		{
			return _studentRepository.GetPageAsync(filter, page, cancellationToken);
		}

		public async Task<Student> GetByIdAsync(int id, CancellationToken cancellationToken)
		{
			Student? student = await _studentRepository.GetByIdAsync(id, cancellationToken);
			if (student is null)
			{
				throw new StudentNotFoundException(id);
			}

			return student;
		}

		// The JWT carries the user id; a student account without a student record is treated as unknown.
		public async Task<Student> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken)
		{
			Student? student = await _studentRepository.GetByUserIdAsync(userId, cancellationToken);
			if (student is null)
			{
				throw new StudentNotFoundException(userId.ToString());
			}

			return student;
		}

		public async Task<Student> CreateAsync(NewStudent newStudent, CancellationToken cancellationToken)
		{
			string studentNumber = newStudent.StudentNumber.Trim();
			string username = newStudent.Username.Trim();
			string email = NormalizeEmail(newStudent.Email);

			await UniqueValueGuard.EnsureAllAreFreeAsync(CreateStudentChecks(studentNumber, username, email), cancellationToken);

			User account = new User
			{
				Username = username,
				Email = email,
				FirstName = newStudent.FirstName.Trim(),
				LastName = newStudent.LastName.Trim(),
				Role = UserRole.Student
			};
			account.PasswordHash = _passwordHasher.HashPassword(account, newStudent.Password);

			Student student = new Student
			{
				StudentNumber = studentNumber,
				User = account
			};

			await AddInitialAssignmentsAsync(student, newStudent.Assignments, cancellationToken);

			await _studentRepository.AddAsync(student, cancellationToken);
			// Reload so the response has its assignments' study block and group navigations.
			return await GetByIdAsync(student.Id, cancellationToken);
		}

		public async Task<Student> UpdateAsync(int id, StudentUpdate update, CancellationToken cancellationToken)
		{
			Student student = await GetByIdAsync(id, cancellationToken);
			User account = NavigationGuard.Loaded(student.User, nameof(Student.User));

			string studentNumber = update.StudentNumber.Trim();
			string email = NormalizeEmail(update.Email);

			await UniqueValueGuard.EnsureAllAreFreeAsync(CreateChangedChecks(student, account, studentNumber, email), cancellationToken);

			student.StudentNumber = studentNumber;
			account.Email = email;
			account.FirstName = update.FirstName.Trim();
			account.LastName = update.LastName.Trim();

			await _studentRepository.SaveChangesAsync(cancellationToken);
			return student;
		}

		public async Task DeleteAsync(int id, CancellationToken cancellationToken)
		{
			Student student = await GetByIdAsync(id, cancellationToken);
			await _studentRepository.DeleteAsync(student, cancellationToken);
		}

		private async Task AddInitialAssignmentsAsync(Student student, IReadOnlyList<NewAssignment> newAssignments, CancellationToken cancellationToken)
		{
			HashSet<int> usedStudyBlockIds = new HashSet<int>();

			foreach (NewAssignment newAssignment in newAssignments)
			{
				if (!usedStudyBlockIds.Add(newAssignment.StudyBlockId))
				{
					throw new DuplicateValueException(StudyBlockField, newAssignment.StudyBlockId.ToString());
				}

				StudentGroup? group = await _studentGroupRepository.GetByIdAsync(newAssignment.StudentGroupId, cancellationToken);
				if (group is null)
				{
					throw new StudentGroupNotFoundException(newAssignment.StudentGroupId);
				}

				AssignmentRules.EnsureGroupBelongsToBlock(group, newAssignment.StudyBlockId);
				AssignmentRules.EnsureGroupHasRoom(group);

				student.Assignments.Add(new Assignment
				{
					StudyBlockId = newAssignment.StudyBlockId,
					StudentGroupId = group.Id
				});
			}
		}

		private IEnumerable<UniqueCheck> CreateStudentChecks(string studentNumber, string username, string email)
		{
			yield return new UniqueCheck(StudentNumberField, studentNumber, _studentRepository.ExistsByStudentNumberAsync);
			yield return new UniqueCheck(UsernameField, username, _userRepository.ExistsByUsernameAsync);
			yield return new UniqueCheck(EmailField, email, _userRepository.ExistsByEmailAsync);
		}

		private IEnumerable<UniqueCheck> CreateChangedChecks(Student student, User account, string studentNumber, string email)
		{
			if (student.StudentNumber != studentNumber)
			{
				yield return new UniqueCheck(StudentNumberField, studentNumber, _studentRepository.ExistsByStudentNumberAsync);
			}

			if (!string.Equals(account.Email, email, StringComparison.OrdinalIgnoreCase))
			{
				yield return new UniqueCheck(EmailField, email, _userRepository.ExistsByEmailAsync);
			}
		}

		private static string NormalizeEmail(string email)
		{
			return email.Trim().ToLowerInvariant();
		}
	}
}