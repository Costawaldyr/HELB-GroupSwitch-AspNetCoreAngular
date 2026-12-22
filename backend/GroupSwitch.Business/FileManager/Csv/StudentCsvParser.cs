using GroupSwitch.Business.FileManager.Models;
using GroupSwitch.Business.Users.Models;
using GroupSwitch.Data.Entities;
using System.Net.Mail;
using System.Security.Cryptography;

namespace GroupSwitch.Business.FileManager.Csv
{
	// Format of etudiants.csv: Matricule;Nom;Prenom;Email;Categories (several categories separated by '|').
	public static class StudentCsvParser
	{
		public const string ExpectedHeader = "Matricule;Nom;Prenom;Email;Categories";
		public const int HeaderLineNumber = 1;
		public const int FirstDataLineNumber = HeaderLineNumber + 1;

		private const char Separator = ';';
		private const char CategorySeparator = '|';
		private const int ExpectedColumnCount = 5;
		private const int StudentNumberColumn = 0;
		private const int LastNameColumn = 1;
		private const int FirstNameColumn = 2;
		private const int EmailColumn = 3;
		private const int CategoriesColumn = 4;
		private const int PasswordByteCount = 24;
		private const string ColumnCountError = "Expected 5 columns separated by ';'.";
		private const string EmptyValueError = "Matricule, Nom, Prenom and Email are required.";
		private const string InvalidEmailError = "Invalid email address.";
		private const string CategoryTooLongError = "A category code is longer than the allowed length.";

		public static bool IsValidHeader(string? headerLine)
		{
			return headerLine?.Trim().TrimStart(CsvText.ByteOrderMark) == ExpectedHeader;
		}

		public static IEnumerable<ParsedStudentLine> ParseLines(IEnumerable<string> lines, int firstLineNumber)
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

		private static ParsedStudentLine ParseLine(string line, int lineNumber)
		{
			string[] columns = line.Split(Separator);

			if (columns.Length != ExpectedColumnCount)
			{
				return Invalid(lineNumber, ColumnCountError);
			}

			string studentNumber = columns[StudentNumberColumn].Trim();
			string lastName = columns[LastNameColumn].Trim();
			string firstName = columns[FirstNameColumn].Trim();
			string email = columns[EmailColumn].Trim();

			if (new[] { studentNumber, lastName, firstName, email }.Any(string.IsNullOrWhiteSpace))
			{
				return Invalid(lineNumber, EmptyValueError);
			}

			if (!MailAddress.TryCreate(email, out _))
			{
				return Invalid(lineNumber, InvalidEmailError);
			}

			List<string> categoryCodes = columns[CategoriesColumn]
				.Split(CategorySeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
				.Distinct(StringComparer.OrdinalIgnoreCase)
				.ToList();

			if (categoryCodes.Any(code => code.Length > VirtualCategory.CodeMaxLength))
			{
				return Invalid(lineNumber, CategoryTooLongError);
			}

			// The file carries no password: the account gets a random one the coordinator replaces later.
			NewStudent student = new(studentNumber, email, email, firstName, lastName, CreateRandomPassword(), new List<NewAssignment>());

			return new ParsedStudentLine(lineNumber, student, categoryCodes, null);
		}

		private static ParsedStudentLine Invalid(int lineNumber, string message)
		{
			return new ParsedStudentLine(lineNumber, null, new List<string>(), message);
		}

		private static string CreateRandomPassword()
		{
			return Convert.ToBase64String(RandomNumberGenerator.GetBytes(PasswordByteCount));
		}
	}
}
