using GroupSwitch.Business.Assignments.Exceptions;
using GroupSwitch.Business.Assignments.Interfaces;
using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Business.FileManager.Csv;
using GroupSwitch.Business.FileManager.Exceptions;
using GroupSwitch.Business.FileManager.Models;
using GroupSwitch.Business.FileManager.Pdf;
using GroupSwitch.Business.FileManager.Services;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GroupSwitch.Business.Groups.Interfaces;
using GroupSwitch.Business.Groups.Models;

namespace GroupSwitch.Tests.FileManager
{
	public class FileManagerServiceTests
	{
		private const string FirstValidLine = "E1;Lovelace;Ada;user1@test.be;B1|Delegue";
		private const string SecondValidLine = "E2;Turing;Alan;user2@test.be;";
		private const string ThirdValidLine = "E3;Hopper;Grace;user3@test.be;";
		private const string DuplicateUsername = "user2@test.be";
		private const string InvalidEmailLine = "E4;Torvalds;Linus;pas-un-email;";
		private const string ByteOrderMarkFreeCharacters = "\uFEFF";
		private const string LineSeparator = "\r\n";

		private readonly Mock<IStudentService> studentService = new();
		private readonly Mock<IStudentGroupRepository> studentGroupRepository = new();
		private readonly Mock<IStudentRepository> studentRepository = new();
		private readonly Mock<IVirtualCategoryRepository> categoryRepository = new();
		private readonly Mock<IStudyBlockService> studyBlockService = new();
		private readonly Mock<IStudentGroupService> studentGroupService = new();
		private readonly Mock<IAssignmentService> assignmentService = new();

		[Fact]
		public async Task ImportStudentsAsync_Should_KeepImporting_When_OneLineIsDuplicate()
		{
			studentService
				.Setup(service => service.CreateAsync(It.IsAny<NewStudent>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(new Student { Id = 1, StudentNumber = "E1" });
			studentService
				.Setup(service => service.CreateAsync(
					It.Is<NewStudent>(student => student.Username == DuplicateUsername),
					It.IsAny<CancellationToken>()))
				.ThrowsAsync(new DuplicateValueException("username", DuplicateUsername));
			using MemoryStream stream = CreateStream(StudentCsvParser.ExpectedHeader, FirstValidLine, SecondValidLine, ThirdValidLine);

			CsvImportReport report = await CreateService().ImportStudentsAsync(stream, CancellationToken.None);

			Assert.Equal(2, report.ImportedCount);
			ImportLineError error = Assert.Single(report.Errors);
			Assert.Equal(3, error.LineNumber);
		}

		[Fact]
		public async Task ImportStudentsAsync_Should_ReportInvalidEmail_When_EmailIsWrong()
		{
			using MemoryStream stream = CreateStream(StudentCsvParser.ExpectedHeader, InvalidEmailLine);

			CsvImportReport report = await CreateService().ImportStudentsAsync(stream, CancellationToken.None);

			Assert.Equal(0, report.ImportedCount);
			Assert.Equal(2, Assert.Single(report.Errors).LineNumber);
			studentService.Verify(
				service => service.CreateAsync(It.IsAny<NewStudent>(), It.IsAny<CancellationToken>()),
				Times.Never);
		}

		[Fact]
		public async Task ImportStudentsAsync_Should_ThrowInvalidCsvFormat_When_HeaderIsWrong()
		{
			using MemoryStream stream = CreateStream("nom;prenom", FirstValidLine);

			await Assert.ThrowsAsync<InvalidCsvFormatException>(() =>
				CreateService().ImportStudentsAsync(stream, CancellationToken.None));
		}

		[Fact]
		public async Task ExportGroupsCsvAsync_Should_WriteOneRowPerStudentAndOneRowPerEmptyGroup()
		{
			studentGroupRepository
				.Setup(repository => repository.GetForExportAsync(null, null, It.IsAny<CancellationToken>()))
				.ReturnsAsync(new List<StudentGroup> { CreateGroupWithTwoStudents(), CreateEmptyGroup() });

			byte[] content = await CreateService().ExportGroupsCsvAsync(null, null, CancellationToken.None);

			string text = Encoding.UTF8.GetString(content).TrimStart(ByteOrderMarkFreeCharacters[0]);
			string[] lines = text.Split(LineSeparator, StringSplitOptions.RemoveEmptyEntries);
			Assert.Equal(
				new[]
				{
					"Bloc;Groupe;Capacite;Effectif;Nom;Prenom",
					"Bloc 2;Groupe A;25;2;Dubois-Martin;Anne-Sophie",
					"Bloc 2;Groupe A;25;2;Énard;Zoé",
					"Bloc 2;Groupe E;25;0;;",
				},
				lines);
		}

		[Fact]
		public async Task ExportGroupsCsvAsync_Should_AskTheRepositoryForTheSelectedScope()
		{
			studentGroupRepository
				.Setup(repository => repository.GetForExportAsync(7, 12, It.IsAny<CancellationToken>()))
				.ReturnsAsync(new List<StudentGroup>());

			byte[] content = await CreateService().ExportGroupsCsvAsync(7, 12, CancellationToken.None);

			string text = Encoding.UTF8.GetString(content).TrimStart(ByteOrderMarkFreeCharacters[0]);
			Assert.Equal("Bloc;Groupe;Capacite;Effectif;Nom;Prenom", text.Trim());
			studentGroupRepository.Verify(
				repository => repository.GetForExportAsync(7, 12, It.IsAny<CancellationToken>()),
				Times.Once);
		}

		[Fact]
		public async Task ExportGroupsPdfAsync_Should_ProducePdfDocument()
		{
			studentGroupRepository
				.Setup(repository => repository.GetForExportAsync(null, null, It.IsAny<CancellationToken>()))
				.ReturnsAsync(new List<StudentGroup> { CreateGroupWithTwoStudents() });

			byte[] content = await CreateService().ExportGroupsPdfAsync(null, null, CancellationToken.None);

			Assert.StartsWith("%PDF", Encoding.ASCII.GetString(content, 0, 4));
		}
		[Fact]
		public async Task ImportGroupsAsync_Should_CreateGroup_And_ReportUnknownBlock()
		{
			studyBlockService
				.Setup(service => service.GetAllAsync(It.IsAny<CancellationToken>()))
				.ReturnsAsync(new List<StudyBlock> { new() { Id = 2, Name = "Bloc 2" } });
			studentGroupService
				.Setup(service => service.GetByStudyBlockAsync(2, It.IsAny<CancellationToken>()))
				.ReturnsAsync(new List<StudentGroup>());
			studentGroupService
				.Setup(service => service.CreateAsync(It.IsAny<NewStudentGroup>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(new StudentGroup { Id = 10, Name = "A", StudyBlockId = 2 });
			using MemoryStream stream = CreateStream(GroupCsvParser.ExpectedHeader, "Bloc 2;A;Groupe A;25", "Bloc 9;A;Groupe A;25");

			CsvImportReport report = await CreateService().ImportGroupsAsync(stream, CancellationToken.None);

			Assert.Equal(1, report.ImportedCount);
			Assert.Equal(3, Assert.Single(report.Errors).LineNumber);
			studentGroupService.Verify(
				service => service.CreateAsync(It.Is<NewStudentGroup>(group => group.StudyBlockId == 2 && group.Name == "A" && group.Capacity == 25), It.IsAny<CancellationToken>()),
				Times.Once);
		}

		[Fact]
		public async Task ImportAssignmentsAsync_Should_AssignStudent_And_ReportUnknownStudent()
		{
			studentRepository
				.Setup(repository => repository.GetByStudentNumberAsync("E1", It.IsAny<CancellationToken>()))
				.ReturnsAsync(new Student { Id = 5, StudentNumber = "E1" });
			studyBlockService
				.Setup(service => service.GetAllAsync(It.IsAny<CancellationToken>()))
				.ReturnsAsync(new List<StudyBlock> { new() { Id = 2, Name = "Bloc 2" } });
			studentGroupService
				.Setup(service => service.GetByStudyBlockAsync(2, It.IsAny<CancellationToken>()))
				.ReturnsAsync(new List<StudentGroup> { new() { Id = 10, Name = "A", StudyBlockId = 2 } });
			using MemoryStream stream = CreateStream(AssignmentCsvParser.ExpectedHeader, "E1;Bloc 2;A", "E9;Bloc 2;A");

			CsvImportReport report = await CreateService().ImportAssignmentsAsync(stream, CancellationToken.None);

			Assert.Equal(1, report.ImportedCount);
			Assert.Equal(3, Assert.Single(report.Errors).LineNumber);
			assignmentService.Verify(
				service => service.UpdateAsync(5, 2, 10, It.IsAny<CancellationToken>()),
				Times.Once);
		}

		[Fact]
		public async Task ImportStudentsAsync_Should_CreateUnknownCategories()
		{
			studentService
				.Setup(service => service.CreateAsync(It.IsAny<NewStudent>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(new Student { Id = 1, StudentNumber = "E1" });
			using MemoryStream stream = CreateStream(StudentCsvParser.ExpectedHeader, FirstValidLine);

			CsvImportReport report = await CreateService().ImportStudentsAsync(stream, CancellationToken.None);

			Assert.Equal(1, report.ImportedCount);
			categoryRepository.Verify(
				repository => repository.AddAsync(It.Is<VirtualCategory>(category => category.Code == "B1" || category.Code == "Delegue"), It.IsAny<CancellationToken>()),
				Times.Exactly(2));
		}

		[Fact]
		public void Write_Should_ProducePdf_When_TheTableSpansManyPages()
		{
			List<GroupExportRow> rows = Enumerable.Range(1, 3000)
				.Select(index => new GroupExportRow("Block 2", "Group A", null, 3000, $"Last{index}", $"Zoé{index}"))
				.ToList();

			byte[] content = new StudentPdfWriter().Write(rows);

			Assert.StartsWith("%PDF", Encoding.ASCII.GetString(content, 0, 4));
		}

		[Fact]
		public void EscapeValue_Should_PrefixApostrophe_When_ValueStartsWithFormulaCharacter()
		{
			string escapedValue = StudentCsvWriter.EscapeValue("=1+1");

			Assert.StartsWith("'=", escapedValue);
		}

		private FileManagerService CreateService()
		{
			return new FileManagerService(
				studentService.Object,
				studentRepository.Object,
				studentGroupRepository.Object,
				categoryRepository.Object,
				studyBlockService.Object,
				studentGroupService.Object,
				assignmentService.Object,
				new StudentPdfWriter());
		}

		private static MemoryStream CreateStream(params string[] lines)
		{
			string text = string.Join(LineSeparator, lines);

			return new MemoryStream(Encoding.UTF8.GetBytes(text));
		}

		private static StudentGroup CreateGroupWithTwoStudents()
		{
			StudyBlock block = new() { Name = "Bloc 2" };

			return new StudentGroup
			{
				Name = "Groupe A",
				Capacity = 25,
				StudyBlock = block,
				Assignments = new List<Assignment>
				{
					new() { Student = CreateStudent("Énard", "Zoé") },
					new() { Student = CreateStudent("Dubois-Martin", "Anne-Sophie") },
				},
			};
		}

		private static StudentGroup CreateEmptyGroup()
		{
			return new StudentGroup { Name = "Groupe E", Capacity = 25, StudyBlock = new StudyBlock { Name = "Bloc 2" } };
		}

		private static Student CreateStudent(string lastName, string firstName)
		{
			return new Student
			{
				StudentNumber = "E1",
				User = new User { Username = lastName, Email = "student@test.be", FirstName = firstName, LastName = lastName },
			};
		}	}
}
