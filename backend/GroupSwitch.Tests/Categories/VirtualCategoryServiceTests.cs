using GroupSwitch.Business.Categories.Exceptions;
using GroupSwitch.Business.Categories.Models;
using GroupSwitch.Business.Categories.Services;
using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;
using Moq;

namespace GroupSwitch.Tests.Categories
{
	public class VirtualCategoryServiceTests
	{
		private const int CategoryId = 4;
		private const int StudentId = 9;

		private readonly Mock<IVirtualCategoryRepository> categoryRepository = new();
		private readonly Mock<IStudentRepository> studentRepository = new();

		[Fact]
		public async Task CreateAsync_Should_ThrowDuplicate_When_CodeAlreadyExists()
		{
			categoryRepository
				.Setup(repository => repository.ExistsByCodeAsync("B1", It.IsAny<CancellationToken>()))
				.ReturnsAsync(true);

			await Assert.ThrowsAsync<DuplicateValueException>(() =>
				CreateService().CreateAsync(new NewVirtualCategory(" B1 ", "Block 1"), CancellationToken.None));

			categoryRepository.Verify(
				repository => repository.AddAsync(It.IsAny<VirtualCategory>(), It.IsAny<CancellationToken>()),
				Times.Never);
		}

		[Fact]
		public async Task DeleteAsync_Should_Refuse_When_StudentsStillUseTheCategory()
		{
			categoryRepository
				.Setup(repository => repository.GetByIdAsync(CategoryId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(new VirtualCategory { Id = CategoryId, Code = "B1" });
			categoryRepository
				.Setup(repository => repository.CountStudentsAsync(CategoryId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(3);

			await Assert.ThrowsAsync<VirtualCategoryInUseException>(() =>
				CreateService().DeleteAsync(CategoryId, CancellationToken.None));

			categoryRepository.Verify(
				repository => repository.DeleteAsync(It.IsAny<VirtualCategory>(), It.IsAny<CancellationToken>()),
				Times.Never);
		}

		[Fact]
		public async Task SetStudentCategoriesAsync_Should_ReplaceCategories_And_KeepAssignments()
		{
			Student student = new() { Id = StudentId, Assignments = [new Assignment { Id = 1 }], VirtualCategories = [new VirtualCategory { Id = 1, Code = "OLD" }] };
			VirtualCategory first = new() { Id = 2, Code = "B1" };
			VirtualCategory second = new() { Id = 3, Code = "DELEGATE" };
			studentRepository
				.Setup(repository => repository.GetByIdAsync(StudentId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(student);
			categoryRepository
				.Setup(repository => repository.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(new List<VirtualCategory> { first, second });

			await CreateService().SetStudentCategoriesAsync(StudentId, [2, 3, 3], CancellationToken.None);

			Assert.Equal(new[] { "B1", "DELEGATE" }, student.VirtualCategories.Select(category => category.Code).ToArray());
			Assert.Single(student.Assignments);
			studentRepository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
		}

		[Fact]
		public async Task SetStudentCategoriesAsync_Should_ThrowNotFound_When_ACategoryDoesNotExist()
		{
			studentRepository
				.Setup(repository => repository.GetByIdAsync(StudentId, It.IsAny<CancellationToken>()))
				.ReturnsAsync(new Student { Id = StudentId });
			categoryRepository
				.Setup(repository => repository.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(new List<VirtualCategory> { new() { Id = 2 } });

			await Assert.ThrowsAsync<VirtualCategoryNotFoundException>(() =>
				CreateService().SetStudentCategoriesAsync(StudentId, [2, 99], CancellationToken.None));

			studentRepository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
		}

		private VirtualCategoryService CreateService()
		{
			return new VirtualCategoryService(categoryRepository.Object, studentRepository.Object);
		}
	}
}
