using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Business.Common.Guards;
using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;
using System.Collections.Generic;
using GroupSwitch.Business.Groups.Exceptions;
using GroupSwitch.Business.Groups.Interfaces;
using GroupSwitch.Business.Groups.Models;
using GroupSwitch.Business.Groups.Rules;

namespace GroupSwitch.Business.Groups.Services
{
	public class StudentGroupService : IStudentGroupService
	{
		private const string NameField = "name";

		private readonly IStudentGroupRepository _studentGroupRepository;
		private readonly IStudyBlockRepository _studyBlockRepository;

		public StudentGroupService(IStudentGroupRepository studentGroupRepository, IStudyBlockRepository studyBlockRepository)
		{
			_studentGroupRepository = studentGroupRepository;
			_studyBlockRepository = studyBlockRepository;
		}

		public async Task<IReadOnlyList<StudentGroup>> GetByStudyBlockAsync(int studyBlockId, CancellationToken cancellationToken)
		{
			await EnsureStudyBlockExistsAsync(studyBlockId, cancellationToken);
			return await _studentGroupRepository.GetByStudyBlockIdAsync(studyBlockId, cancellationToken);
		}

		public async Task<StudentGroup> GetByIdAsync(int id, CancellationToken cancellationToken)
		{
			StudentGroup? studentGroup = await _studentGroupRepository.GetByIdAsync(id, cancellationToken);
			if (studentGroup is null)
			{
				throw new StudentGroupNotFoundException(id);
			}

			return studentGroup;
		}

		public async Task<StudentGroup> CreateAsync(NewStudentGroup newGroup, CancellationToken cancellationToken)
		{
			string name = newGroup.Name.Trim();

			await EnsureStudyBlockExistsAsync(newGroup.StudyBlockId, cancellationToken);
			EnsureCapacityIsValid(newGroup.Capacity);
			await EnsureNameIsFreeInBlockAsync(newGroup.StudyBlockId, name, cancellationToken);

			StudentGroup studentGroup = new StudentGroup
			{
				Name = name,
				Capacity = newGroup.Capacity,
				StudyBlockId = newGroup.StudyBlockId
			};

			await _studentGroupRepository.AddAsync(studentGroup, cancellationToken);
			return studentGroup;
		}

		public async Task<StudentGroup> UpdateAsync(int id, StudentGroupUpdate update, CancellationToken cancellationToken)
		{
			StudentGroup studentGroup = await GetByIdAsync(id, cancellationToken);

			if (studentGroup.StudyBlockId is not int studyBlockId)
			{
				throw new GroupWithoutStudyBlockException(id);
			}

			string name = update.Name.Trim();
			EnsureCapacityIsValid(update.Capacity);

			int assignedCount = studentGroup.Assignments.Count;
			if (update.Capacity < assignedCount)
			{
				throw new CapacityBelowAssignmentsException(update.Capacity, assignedCount);
			}

			bool isNameChanged = studentGroup.Name != name;
			if (isNameChanged)
			{
				await EnsureNameIsFreeInBlockAsync(studyBlockId, name, cancellationToken);
			}

			studentGroup.Name = name;
			studentGroup.Capacity = update.Capacity;

			await _studentGroupRepository.SaveChangesAsync(cancellationToken);
			return studentGroup;
		}

		public async Task DeleteAsync(int id, CancellationToken cancellationToken)
		{
			StudentGroup studentGroup = await GetByIdAsync(id, cancellationToken);
			if (studentGroup.Assignments.Count > 0)
			{
				throw new StudentGroupNotEmptyException(id);
			}

			await _studentGroupRepository.DeleteAsync(studentGroup, cancellationToken);
		}

		private async Task EnsureStudyBlockExistsAsync(int studyBlockId, CancellationToken cancellationToken)
		{
			StudyBlock? studyBlock = await _studyBlockRepository.GetByIdAsync(studyBlockId, cancellationToken);
			if (studyBlock is null)
			{
				throw new StudyBlockNotFoundException(studyBlockId);
			}
		}

		private static void EnsureCapacityIsValid(int capacity)
		{
			if (capacity < StudentGroupRules.MinimumCapacity || capacity > StudentGroupRules.MaximumCapacity)
			{
				throw new InvalidCapacityException(capacity);
			}
		}

		private Task EnsureNameIsFreeInBlockAsync(int studyBlockId, string name, CancellationToken cancellationToken)
		{
			UniqueCheck nameCheck = new UniqueCheck(
				NameField,
				name,
				(value, token) => _studentGroupRepository.ExistsByNameInBlockAsync(studyBlockId, value, token));

			return UniqueValueGuard.EnsureAllAreFreeAsync([nameCheck], cancellationToken);
		}
	}
}