using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Business.Users.Models;
using GroupSwitch.Business.Users.Services;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories;
using GroupSwitch.Data.Repositories.Interfaces;
using GroupSwitch.Tests.Common;
using GroupSwitch.Tests.Common;
using Moq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using GroupSwitch.Business.Groups.Exceptions;
using GroupSwitch.Business.Groups.Models;
using GroupSwitch.Business.Groups.Services;

namespace GroupSwitch.Tests.UserTest
{
	public class StudentGroupServiceTests
	{
		private const int GroupId = 10;
		private const int StudyBlockId = 1;
		private const string StudyBlockName = "B1";
		private const string GroupName = "ES B1";
		private const int ValidCapacity = 20;
		private const int BelowMinimumCapacity = 0;
		private const int TooSmallCapacity = 1;
		private const int AssignedStudentsCount = 2;

		private readonly Mock<IStudentGroupRepository> _studentGroupRepositoryMock = new Mock<IStudentGroupRepository>();
		private readonly Mock<IStudyBlockRepository> _studyBlockRepositoryMock = new Mock<IStudyBlockRepository>();
		private readonly StudentGroupService _studentGroupService;

		public StudentGroupServiceTests()
		{
			_studentGroupService = new StudentGroupService(
				_studentGroupRepositoryMock.Object,
				_studyBlockRepositoryMock.Object);
		}

		[Fact]
		public async Task CreateAsync_Should_ThrowInvalidCapacity_When_CapacityIsBelowMinimum()
		{
			SetupStudyBlockFound(TestDataFactory.CreateStudyBlock(StudyBlockId, StudyBlockName));
			NewStudentGroup newStudentGroup = new NewStudentGroup(StudyBlockId, GroupName, BelowMinimumCapacity);

			await Assert.ThrowsAsync<InvalidCapacityException>(
				() => _studentGroupService.CreateAsync(newStudentGroup, CancellationToken.None));
		}

		[Fact]
		public async Task UpdateAsync_Should_ThrowCapacityBelowAssignments_When_CapacityIsLowerThanAssignedCount()
		{
			StudentGroup studentGroup = TestDataFactory.CreateStudentGroup(GroupId, ValidCapacity, AssignedStudentsCount);
			SetupGroupFound(studentGroup);
			SetupStudyBlockFound(TestDataFactory.CreateStudyBlock(StudyBlockId, StudyBlockName));
			StudentGroupUpdate studentGroupUpdate = new StudentGroupUpdate(GroupName, TooSmallCapacity);

			await Assert.ThrowsAsync<CapacityBelowAssignmentsException>(
				() => _studentGroupService.UpdateAsync(GroupId, studentGroupUpdate, CancellationToken.None));
		}

		[Fact]
		public async Task UpdateAsync_Should_ThrowStudentGroupNotFound_When_GroupDoesNotExist()
		{
			SetupGroupMissing();
			StudentGroupUpdate studentGroupUpdate = new StudentGroupUpdate(GroupName, ValidCapacity);

			await Assert.ThrowsAsync<StudentGroupNotFoundException>(
				() => _studentGroupService.UpdateAsync(GroupId, studentGroupUpdate, CancellationToken.None));
		}

		[Fact]
		public async Task UpdateAsync_Should_ThrowGroupWithoutStudyBlock_When_GroupHasNoStudyBlock()
		{
			StudentGroup studentGroup = TestDataFactory.CreateStudentGroup(GroupId, ValidCapacity, 0);
			studentGroup.StudyBlockId = null;
			studentGroup.StudyBlock = null;
			SetupGroupFound(studentGroup);
			StudentGroupUpdate studentGroupUpdate = new StudentGroupUpdate(GroupName, ValidCapacity);

			await Assert.ThrowsAsync<GroupWithoutStudyBlockException>(
				() => _studentGroupService.UpdateAsync(GroupId, studentGroupUpdate, CancellationToken.None));
		}

		[Fact]
		public async Task DeleteAsync_Should_ThrowStudentGroupNotEmpty_When_GroupHasAssignments()
		{
			StudentGroup studentGroup = TestDataFactory.CreateStudentGroup(GroupId, ValidCapacity, AssignedStudentsCount);
			SetupGroupFound(studentGroup);

			await Assert.ThrowsAsync<StudentGroupNotEmptyException>(
				() => _studentGroupService.DeleteAsync(GroupId, CancellationToken.None));
		}

		private void SetupGroupFound(StudentGroup studentGroup)
		{
			_studentGroupRepositoryMock
				.Setup(repository => repository.GetByIdAsync(GroupId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(studentGroup);
		}

		private void SetupGroupMissing()
		{
			_studentGroupRepositoryMock
				.Setup(repository => repository.GetByIdAsync(GroupId, It.IsAny<CancellationToken>()))
				.ReturnsAsync((StudentGroup?)null);
		}

		private void SetupStudyBlockFound(StudyBlock studyBlock)
		{
			_studyBlockRepositoryMock
				.Setup(repository => repository.GetByIdAsync(studyBlock.Id, It.IsAny<CancellationToken>()))
				.ReturnsAsync(studyBlock);
		}
	}
}