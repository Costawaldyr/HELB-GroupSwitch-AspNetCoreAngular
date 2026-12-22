using GroupSwitch.Business.FileManager.Models;

namespace GroupSwitch.Business.FileManager.Csv
{
	// Format of groupes.csv: Bloc;CodeGroupe;Nom;Capacite.
	// CodeGroupe is stored as the group name; Nom is a label that has no column in the database yet.
	public static class GroupCsvParser
	{
		public const string ExpectedHeader = "Bloc;CodeGroupe;Nom;Capacite";
		public const int FirstDataLineNumber = 2;

		private const char Separator = ';';
		private const int ExpectedColumnCount = 4;
		private const int BlockColumn = 0;
		private const int GroupCodeColumn = 1;
		private const int CapacityColumn = 3;
		private const string ColumnCountError = "Expected 4 columns separated by ';'.";
		private const string EmptyValueError = "Bloc and CodeGroupe are required.";
		private const string InvalidCapacityError = "Capacite must be a whole number.";

		public static bool IsValidHeader(string? headerLine)
		{
			return headerLine?.Trim().TrimStart(CsvText.ByteOrderMark) == ExpectedHeader;
		}

		public static IEnumerable<ParsedGroupLine> ParseLines(IEnumerable<string> lines, int firstLineNumber)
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

		private static ParsedGroupLine ParseLine(string line, int lineNumber)
		{
			string[] columns = line.Split(Separator);

			if (columns.Length != ExpectedColumnCount)
			{
				return new ParsedGroupLine(lineNumber, null, ColumnCountError);
			}

			string blockName = columns[BlockColumn].Trim();
			string groupCode = columns[GroupCodeColumn].Trim();

			if (blockName.Length == 0 || groupCode.Length == 0)
			{
				return new ParsedGroupLine(lineNumber, null, EmptyValueError);
			}

			if (!int.TryParse(columns[CapacityColumn].Trim(), out int capacity))
			{
				return new ParsedGroupLine(lineNumber, null, InvalidCapacityError);
			}

			return new ParsedGroupLine(lineNumber, new GroupImportLine(blockName, groupCode, capacity), null);
		}
	}
}
