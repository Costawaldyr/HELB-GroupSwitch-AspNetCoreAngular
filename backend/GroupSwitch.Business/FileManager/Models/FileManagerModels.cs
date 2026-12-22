using GroupSwitch.Business.Users.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.FileManager.Models
{
	// Each parsed line holds either its data or the reason why the line is invalid.
	public record ParsedStudentLine(int LineNumber, NewStudent? Student, IReadOnlyList<string> CategoryCodes, string? ErrorMessage);

	public record GroupImportLine(string StudyBlockName, string GroupName, int Capacity);

	public record ParsedGroupLine(int LineNumber, GroupImportLine? Group, string? ErrorMessage);

	public record AssignmentImportLine(string StudentNumber, string StudyBlockName, string GroupName);

	public record ParsedAssignmentLine(int LineNumber, AssignmentImportLine? Assignment, string? ErrorMessage);

	public record ImportLineError(int LineNumber, string Message);

	public record CsvImportReport(int ImportedCount, IReadOnlyList<ImportLineError> Errors);

	// One line of the group export: a student of a group, or a group without students (empty names).
	public record GroupExportRow(
		string StudyBlockName,
		string GroupName,
		int? Capacity,
		int Headcount,
		string LastName,
		string FirstName
	);
}
