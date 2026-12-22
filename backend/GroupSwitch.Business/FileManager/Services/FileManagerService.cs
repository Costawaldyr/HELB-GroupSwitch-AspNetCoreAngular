using GroupSwitch.Business.Assignments.Exceptions;
using GroupSwitch.Business.Assignments.Interfaces;
using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Business.FileManager.Csv;
using GroupSwitch.Business.FileManager.Exceptions;
using GroupSwitch.Business.FileManager.Interfaces;
using GroupSwitch.Business.FileManager.Models;
using GroupSwitch.Business.FileManager.Pdf;
using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GroupSwitch.Business.Groups.Exceptions;
using GroupSwitch.Business.Groups.Interfaces;
using GroupSwitch.Business.Groups.Models;

namespace GroupSwitch.Business.FileManager.Services
{
	public class FileManagerService : IFileManagerService
	{
		private const int HeaderIndex = 0;
		private const int FirstDataIndex = 1;

		private readonly IStudentService _studentService;
		private readonly IStudentRepository _studentRepository;
		private readonly IStudentGroupRepository _studentGroupRepository;
		private readonly IVirtualCategoryRepository _virtualCategoryRepository;
		private readonly IStudyBlockService _studyBlockService;
		private readonly IStudentGroupService _studentGroupService;
		private readonly IAssignmentService _assignmentService;
		private readonly StudentPdfWriter _studentPdfWriter;

		public FileManagerService(
			IStudentService studentService,
			IStudentRepository studentRepository,
			IStudentGroupRepository studentGroupRepository,
			IVirtualCategoryRepository virtualCategoryRepository,
			IStudyBlockService studyBlockService,
			IStudentGroupService studentGroupService,
			IAssignmentService assignmentService,
			StudentPdfWriter studentPdfWriter)
		{
			_studentService = studentService;
			_studentRepository = studentRepository;
			_studentGroupRepository = studentGroupRepository;
			_virtualCategoryRepository = virtualCategoryRepository;
			_studyBlockService = studyBlockService;
			_studentGroupService = studentGroupService;
			_assignmentService = assignmentService;
			_studentPdfWriter = studentPdfWriter;
		}

		public async Task<CsvImportReport> ImportStudentsAsync(Stream csvStream, CancellationToken cancellationToken)
		{
			IReadOnlyList<string> lines = await ReadLinesAsync(csvStream, cancellationToken);
			EnsureHeader(lines, StudentCsvParser.IsValidHeader, StudentCsvParser.ExpectedHeader);

			IEnumerable<ParsedStudentLine> parsedLines = StudentCsvParser.ParseLines(lines.Skip(FirstDataIndex), StudentCsvParser.FirstDataLineNumber);

			List<ImportLineError> errors = [];
			int importedCount = 0;

			foreach (ParsedStudentLine parsedLine in parsedLines)
			{
				if (parsedLine.Student is null)
				{
					errors.Add(new ImportLineError(parsedLine.LineNumber, parsedLine.ErrorMessage ?? string.Empty));
					continue;
				}

				try
				{
					Student student = await _studentService.CreateAsync(parsedLine.Student, cancellationToken);
					await AddCategoriesAsync(student, parsedLine.CategoryCodes, cancellationToken);
					importedCount++;
				}
				catch (DuplicateValueException exception)
				{
					errors.Add(new ImportLineError(parsedLine.LineNumber, exception.Message));
				}
			}

			return new CsvImportReport(importedCount, errors);
		}

		public async Task<CsvImportReport> ImportGroupsAsync(Stream csvStream, CancellationToken cancellationToken)
		{
			IReadOnlyList<string> lines = await ReadLinesAsync(csvStream, cancellationToken);
			EnsureHeader(lines, GroupCsvParser.IsValidHeader, GroupCsvParser.ExpectedHeader);

			IEnumerable<ParsedGroupLine> parsedLines = GroupCsvParser.ParseLines(lines.Skip(FirstDataIndex), GroupCsvParser.FirstDataLineNumber);
			Dictionary<string, StudyBlock> blocksByName = await LoadBlocksByNameAsync(cancellationToken);
			Dictionary<int, List<StudentGroup>> groupsByBlockId = [];

			List<ImportLineError> errors = [];
			int importedCount = 0;

			foreach (ParsedGroupLine parsedLine in parsedLines)
			{
				if (parsedLine.Group is null)
				{
					errors.Add(new ImportLineError(parsedLine.LineNumber, parsedLine.ErrorMessage ?? string.Empty));
					continue;
				}

				if (!blocksByName.TryGetValue(parsedLine.Group.StudyBlockName, out StudyBlock? block))
				{
					errors.Add(new ImportLineError(parsedLine.LineNumber, $"Unknown study block '{parsedLine.Group.StudyBlockName}'."));
					continue;
				}

				try
				{
					List<StudentGroup> groups = await LoadGroupsOfBlockAsync(block.Id, groupsByBlockId, cancellationToken);
					await CreateOrUpdateGroupAsync(block, groups, parsedLine.Group, cancellationToken);
					importedCount++;
				}
				catch (Exception exception) when (exception is DuplicateValueException or InvalidCapacityException or CapacityBelowAssignmentsException)
				{
					errors.Add(new ImportLineError(parsedLine.LineNumber, exception.Message));
				}
			}

			return new CsvImportReport(importedCount, errors);
		}

		public async Task<CsvImportReport> ImportAssignmentsAsync(Stream csvStream, CancellationToken cancellationToken)
		{
			IReadOnlyList<string> lines = await ReadLinesAsync(csvStream, cancellationToken);
			EnsureHeader(lines, AssignmentCsvParser.IsValidHeader, AssignmentCsvParser.ExpectedHeader);

			IEnumerable<ParsedAssignmentLine> parsedLines = AssignmentCsvParser.ParseLines(lines.Skip(FirstDataIndex), AssignmentCsvParser.FirstDataLineNumber);
			Dictionary<string, StudyBlock> blocksByName = await LoadBlocksByNameAsync(cancellationToken);
			Dictionary<int, List<StudentGroup>> groupsByBlockId = [];

			List<ImportLineError> errors = [];
			int importedCount = 0;

			foreach (ParsedAssignmentLine parsedLine in parsedLines)
			{
				if (parsedLine.Assignment is null)
				{
					errors.Add(new ImportLineError(parsedLine.LineNumber, parsedLine.ErrorMessage ?? string.Empty));
					continue;
				}

				string? error = await TryAssignAsync(parsedLine.Assignment, blocksByName, groupsByBlockId, cancellationToken);

				if (error is null)
				{
					importedCount++;
				}
				else
				{
					errors.Add(new ImportLineError(parsedLine.LineNumber, error));
				}
			}

			return new CsvImportReport(importedCount, errors);
		}

		public async Task<byte[]> ExportGroupsCsvAsync(int? studyBlockId, int? studentGroupId, CancellationToken cancellationToken)
		{
			IReadOnlyList<GroupExportRow> rows = await BuildExportRowsAsync(studyBlockId, studentGroupId, cancellationToken);
			string csvText = StudentCsvWriter.Write(rows);

			return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(csvText);
		}

		public async Task<byte[]> ExportGroupsPdfAsync(int? studyBlockId, int? studentGroupId, CancellationToken cancellationToken)
		{
			IReadOnlyList<GroupExportRow> rows = await BuildExportRowsAsync(studyBlockId, studentGroupId, cancellationToken);

			return _studentPdfWriter.Write(rows);
		}

		private static void EnsureHeader(IReadOnlyList<string> lines, Func<string?, bool> isValidHeader, string expectedHeader)
		{
			if (lines.Count == 0 || !isValidHeader(lines[HeaderIndex]))
			{
				throw new InvalidCsvFormatException(expectedHeader);
			}
		}

		// Categories are administrative labels: an unknown code creates the category.
		private async Task AddCategoriesAsync(Student student, IReadOnlyList<string> categoryCodes, CancellationToken cancellationToken)
		{
			if (categoryCodes.Count == 0)
			{
				return;
			}

			foreach (string code in categoryCodes)
			{
				VirtualCategory? category = await _virtualCategoryRepository.GetByCodeAsync(code, cancellationToken);

				if (category is null)
				{
					category = new VirtualCategory { Code = code, Name = code };
					await _virtualCategoryRepository.AddAsync(category, cancellationToken);
				}

				student.VirtualCategories.Add(category);
			}

			await _studentRepository.SaveChangesAsync(cancellationToken);
		}

		private async Task<Dictionary<string, StudyBlock>> LoadBlocksByNameAsync(CancellationToken cancellationToken)
		{
			IReadOnlyList<StudyBlock> blocks = await _studyBlockService.GetAllAsync(cancellationToken);
			Dictionary<string, StudyBlock> blocksByName = new(StringComparer.OrdinalIgnoreCase);

			foreach (StudyBlock block in blocks)
			{
				blocksByName.TryAdd(block.Name, block);
			}

			return blocksByName;
		}

		private async Task<List<StudentGroup>> LoadGroupsOfBlockAsync(int studyBlockId, Dictionary<int, List<StudentGroup>> groupsByBlockId, CancellationToken cancellationToken)
		{
			if (!groupsByBlockId.TryGetValue(studyBlockId, out List<StudentGroup>? groups))
			{
				groups = (await _studentGroupService.GetByStudyBlockAsync(studyBlockId, cancellationToken)).ToList();
				groupsByBlockId[studyBlockId] = groups;
			}

			return groups;
		}

		private async Task CreateOrUpdateGroupAsync(StudyBlock block, List<StudentGroup> groups, GroupImportLine line, CancellationToken cancellationToken)
		{
			StudentGroup? existingGroup = groups.FirstOrDefault(group => string.Equals(group.Name, line.GroupName, StringComparison.OrdinalIgnoreCase));

			if (existingGroup is null)
			{
				StudentGroup createdGroup = await _studentGroupService.CreateAsync(new NewStudentGroup(block.Id, line.GroupName, line.Capacity), cancellationToken);
				groups.Add(createdGroup);
				return;
			}

			await _studentGroupService.UpdateAsync(existingGroup.Id, new StudentGroupUpdate(existingGroup.Name, line.Capacity), cancellationToken);
		}

		// Returns the reason why the assignment was refused, or null when it was saved.
		private async Task<string?> TryAssignAsync(AssignmentImportLine line, Dictionary<string, StudyBlock> blocksByName, Dictionary<int, List<StudentGroup>> groupsByBlockId, CancellationToken cancellationToken)
		{
			Student? student = await _studentRepository.GetByStudentNumberAsync(line.StudentNumber, cancellationToken);
			if (student is null)
			{
				return $"Unknown student number '{line.StudentNumber}'.";
			}

			if (!blocksByName.TryGetValue(line.StudyBlockName, out StudyBlock? block))
			{
				return $"Unknown study block '{line.StudyBlockName}'.";
			}

			List<StudentGroup> groups = await LoadGroupsOfBlockAsync(block.Id, groupsByBlockId, cancellationToken);
			StudentGroup? group = groups.FirstOrDefault(candidate => string.Equals(candidate.Name, line.GroupName, StringComparison.OrdinalIgnoreCase));
			if (group is null)
			{
				return $"Unknown group '{line.GroupName}' in study block '{block.Name}'.";
			}

			try
			{
				await _assignmentService.UpdateAsync(student.Id, block.Id, group.Id, cancellationToken);
				return null;
			}
			catch (Exception exception) when (exception is GroupFullException or GroupNotInBlockException)
			{
				return exception.Message;
			}
		}

		private async Task<IReadOnlyList<GroupExportRow>> BuildExportRowsAsync(int? studyBlockId, int? studentGroupId, CancellationToken cancellationToken)
		{
			IReadOnlyList<StudentGroup> groups = await _studentGroupRepository.GetForExportAsync(studyBlockId, studentGroupId, cancellationToken);

			return groups.SelectMany(ToExportRows).ToList();
		}

		// A group without students still appears once, so the coordinator sees the empty groups.
		private static IEnumerable<GroupExportRow> ToExportRows(StudentGroup group)
		{
			string blockName = group.StudyBlock?.Name ?? string.Empty;
			int headcount = group.Assignments.Count;

			if (headcount == 0)
			{
				yield return new GroupExportRow(blockName, group.Name, group.Capacity, headcount, string.Empty, string.Empty);
				yield break;
			}

			IEnumerable<User> users = group.Assignments
				.Select(assignment => assignment.Student!.User!)
				.OrderBy(user => user.LastName)
				.ThenBy(user => user.FirstName);

			foreach (User user in users)
			{
				yield return new GroupExportRow(blockName, group.Name, group.Capacity, headcount, user.LastName, user.FirstName);
			}
		}

		private static async Task<IReadOnlyList<string>> ReadLinesAsync(Stream csvStream, CancellationToken cancellationToken)
		{
			using StreamReader reader = new(csvStream, leaveOpen: true);
			List<string> lines = [];
			string? line = await reader.ReadLineAsync(cancellationToken);

			while (line is not null)
			{
				lines.Add(line);
				line = await reader.ReadLineAsync(cancellationToken);
			}

			return lines;
		}
	}
}
