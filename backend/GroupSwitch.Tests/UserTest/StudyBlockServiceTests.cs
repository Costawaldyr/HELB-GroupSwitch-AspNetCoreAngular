using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Business.Users.Services;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories;
using GroupSwitch.Data.Repositories.Interfaces;
using GroupSwitch.Tests.Common;
using Moq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using GroupSwitch.Business.Groups.Exceptions;
using GroupSwitch.Business.Groups.Services;

namespace GroupSwitch.Tests.UserTest
{
	public class StudyBlockServiceTests
	{
		private const int StudyBlockId = 1;
		private const string StudyBlockName = "B1";
		private const int GroupId = 10;
		private const int ValidCapacity = 20;

		private readonly Mock<IStudyBlockRepository> _studyBlockRepositoryMock = new Mock<IStudyBlockRepository>();
		private readonly StudyBlockService _studyBlockService;

		public StudyBlockServiceTests()
		{
			_studyBlockService = new StudyBlockService(_studyBlockRepositoryMock.Object);
		}

		[Fact]
		public async Task DeleteAsync_Should_ThrowStudyBlockNotEmpty_When_BlockContainsGroups()
		{
			StudyBlock studyBlock = TestDataFactory.CreateStudyBlock(StudyBlockId, StudyBlockName);
			studyBlock.Groups.Add(TestDataFactory.CreateStudentGroup(GroupId, ValidCapacity, 0));
			SetupStudyBlockFound(studyBlock);

			await Assert.ThrowsAsync<StudyBlockNotEmptyException>(
				() => _studyBlockService.DeleteAsync(StudyBlockId, CancellationToken.None));
		}

		[Fact]
		public async Task DeleteAsync_Should_ThrowStudyBlockNotFound_When_BlockDoesNotExist()
		{
			SetupStudyBlockMissing();

			await Assert.ThrowsAsync<StudyBlockNotFoundException>(
				() => _studyBlockService.DeleteAsync(StudyBlockId, CancellationToken.None));
		}

		private void SetupStudyBlockFound(StudyBlock studyBlock)
		{
			_studyBlockRepositoryMock
				.Setup(repository => repository.GetByIdAsync(StudyBlockId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(studyBlock);
		}

		private void SetupStudyBlockMissing()
		{
			_studyBlockRepositoryMock
				.Setup(repository => repository.GetByIdAsync(StudyBlockId, It.IsAny<CancellationToken>()))
				.ReturnsAsync((StudyBlock?)null);
		}
	}
}