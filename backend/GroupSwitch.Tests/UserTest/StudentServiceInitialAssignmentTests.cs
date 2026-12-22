using GroupSwitch.Business.Assignments.Exceptions;
using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Business.Users.Models;
using GroupSwitch.Business.Users.Services;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;
using GroupSwitch.Tests.Common;
using Microsoft.AspNetCore.Identity;
using Moq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace GroupSwitch.Tests.UserTest
{
	public class StudentServiceInitialAssignmentTests
	{
		private const string StudentNumber = "20260001";
		private const string Username = "student1";
		private const string Email = "student1@test.local";
		private const string FirstName = "Ada";
		private const string LastName = "Lovelace";
		private const string Password = "Password123!";
		private const string HashedPassword = "hashed-password";
		private const int StudyBlockId = TestDataFactory.DefaultStudyBlockId;
		private const int OtherStudyBlockId = 2;
		private const int GroupId = 10;
		private const int FullCapacity = 1;
		private const int ExistingAssignmentsInFullGroup = 1;
		private const int ValidCapacity = 20;

		private readonly Mock<IStudentRepository> _studentRepositoryMock = new Mock<IStudentRepository>();
		private readonly Mock<IUserRepository> _userRepositoryMock = new Mock<IUserRepository>();
		private readonly Mock<IStudentGroupRepository> _studentGroupRepositoryMock = new Mock<IStudentGroupRepository>();
		private readonly Mock<IPasswordHasher<User>> _passwordHasherMock = new Mock<IPasswordHasher<User>>();
		private readonly StudentService _studentService;

		public StudentServiceInitialAssignmentTests()
		{
			_studentService = new StudentService(
				_studentRepositoryMock.Object,
				_userRepositoryMock.Object,
				_studentGroupRepositoryMock.Object,
				_passwordHasherMock.Object
			);

			_passwordHasherMock.Setup(hasher => hasher.HashPassword(It.IsAny<User>(), Password))
				.Returns(HashedPassword);
		}

		[Fact]
		public async Task CreateAsync_Should_AddAssignmentsToStudent_When_GroupsAreValid()
		{
			SetupGroupFound(TestDataFactory.CreateStudentGroup(GroupId, ValidCapacity, 0));
			NewStudent newStudent = CreateNewStudent(new List<NewAssignment> { new NewAssignment(StudyBlockId, GroupId) });

			// CreateAsync reloads the saved student, so the repository must return what AddAsync received.
			Student? savedStudent = null;
			_studentRepositoryMock
				.Setup(repository => repository.AddAsync(It.IsAny<Student>(), It.IsAny<CancellationToken>()))
				.Callback<Student, CancellationToken>((student, _) => savedStudent = student)
				.Returns(Task.CompletedTask);
			_studentRepositoryMock
				.Setup(repository => repository.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(() => savedStudent);

			await _studentService.CreateAsync(newStudent, CancellationToken.None);

			_studentRepositoryMock.Verify(
				repository => repository.AddAsync(
					It.Is<Student>(student =>
						student.Assignments.Count == 1
						&& student.Assignments[0].StudyBlockId == StudyBlockId
						&& student.Assignments[0].StudentGroupId == GroupId),
					It.IsAny<CancellationToken>()),
				Times.Once);
		}

		[Fact]
		public async Task CreateAsync_Should_ThrowGroupFullAndNotSave_When_GroupHasNoRoom()
		{
			SetupGroupFound(TestDataFactory.CreateStudentGroup(GroupId, FullCapacity, ExistingAssignmentsInFullGroup));
			NewStudent newStudent = CreateNewStudent(new List<NewAssignment> { new NewAssignment(StudyBlockId, GroupId) });

			await Assert.ThrowsAsync<GroupFullException>(
				() => _studentService.CreateAsync(newStudent, CancellationToken.None));

			_studentRepositoryMock.Verify(
				repository => repository.AddAsync(It.IsAny<Student>(), It.IsAny<CancellationToken>()),
				Times.Never);
		}

		[Fact]
		public async Task CreateAsync_Should_ThrowGroupNotInBlock_When_GroupBelongsToAnotherBlock()
		{
			SetupGroupFound(TestDataFactory.CreateStudentGroup(GroupId, ValidCapacity, 0));
			NewStudent newStudent = CreateNewStudent(new List<NewAssignment> { new NewAssignment(OtherStudyBlockId, GroupId) });

			await Assert.ThrowsAsync<GroupNotInBlockException>(
				() => _studentService.CreateAsync(newStudent, CancellationToken.None));
		}

		[Fact]
		public async Task CreateAsync_Should_ThrowDuplicateValue_When_SameBlockIsRequestedTwice()
		{
			SetupGroupFound(TestDataFactory.CreateStudentGroup(GroupId, ValidCapacity, 0));
			NewStudent newStudent = CreateNewStudent(new List<NewAssignment>
			{
				new NewAssignment(StudyBlockId, GroupId),
				new NewAssignment(StudyBlockId, GroupId)
			});

			await Assert.ThrowsAsync<DuplicateValueException>(
				() => _studentService.CreateAsync(newStudent, CancellationToken.None));
		}

		private NewStudent CreateNewStudent(IReadOnlyList<NewAssignment> assignments)
		{
			return new NewStudent(StudentNumber, Username, Email, FirstName, LastName, Password, assignments);
		}

		private void SetupGroupFound(StudentGroup studentGroup)
		{
			_studentGroupRepositoryMock
				.Setup(repository => repository.GetByIdAsync(GroupId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(studentGroup);
		}
	}
}