using GroupSwitch.Business.FileManager.Models;

namespace GroupSwitch.Business.FileManager.Csv
{
	// Format of affectations.csv: Matricule;Bloc;CodeGroupe.
	public static class AssignmentCsvParser
	{
		public const string ExpectedHeader = "Matricule;Bloc;CodeGroupe";
		public const int FirstDataLineNumber = 2;

		private const char Separator = ';';
		private const int ExpectedColumnCount = 3;
		private const int StudentNumberColumn = 0;
		private const int BlockColumn = 1;
		private const int GroupCodeColumn = 2;
		private const string ColumnCountError = "Expected 3 columns separated by ';'.";
		private const string EmptyValueError = "Matricule, Bloc and CodeGroupe are required.";

		public static bool IsValidHeader(string? headerLine)
		{
			return headerLine?.Trim().TrimStart(CsvText.ByteOrderMark) == ExpectedHeader;
		}

		public static IEnumerable<ParsedAssignmentLine> ParseLines(IEnumerable<string> lines, int firstLineNumber)
		{
			int lineNumber = firstLineNumber;

			foreach (string line in lines)
			{
				if (!string.IsNullOrWhiteSpace(line))
				{
					yield return ParseLine(line, lineNumber);
				}

				lineNumber++;
			}
		}

		private static ParsedAssignmentLine ParseLine(string line, int lineNumber)
		{
			string[] columns = line.Split(Separator);

			if (columns.Length != ExpectedColumnCount)
			{
				return new ParsedAssignmentLine(lineNumber, null, ColumnCountError);
			}

			string studentNumber = columns[StudentNumberColumn].Trim();
			string blockName = columns[BlockColumn].Trim();
			string groupCode = columns[GroupCodeColumn].Trim();

			if (studentNumber.Length == 0 || blockName.Length == 0 || groupCode.Length == 0)
			{
				return new ParsedAssignmentLine(lineNumber, null, EmptyValueError);
			}

			return new ParsedAssignmentLine(lineNumber, new AssignmentImportLine(studentNumber, blockName, groupCode), null);
		}
	}
}
