using GroupSwitch.Business.FileManager.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.FileManager.Csv
{
	public static class StudentCsvWriter
	{
		public const string ExportHeader = "Bloc;Groupe;Capacite;Effectif;Nom;Prenom";

		private const char Separator = ';';
		private const char QuoteCharacter = '"';
		private const string LineBreak = "\r\n";
		private const string FormulaPrefixCharacters = "=+-@";
		private const string NeutralPrefix = "'";

		public static string Write(IEnumerable<GroupExportRow> rows)
		{
			StringBuilder builder = new();
			builder.Append(ExportHeader).Append(LineBreak);

			foreach (GroupExportRow row in rows)
			{
				builder.Append(string.Join(Separator, ToColumns(row))).Append(LineBreak);
			}

			return builder.ToString();
		}

		public static string EscapeValue(string value)
		{
			string neutralValue = value.Length > 0 && FormulaPrefixCharacters.Contains(value[0])
				? NeutralPrefix + value
				: value;

			if (neutralValue.Contains(Separator) || neutralValue.Contains(QuoteCharacter))
			{
				string doubledQuotes = neutralValue.Replace(QuoteCharacter.ToString(), $"{QuoteCharacter}{QuoteCharacter}");

				return $"{QuoteCharacter}{doubledQuotes}{QuoteCharacter}";
			}

			return neutralValue;
		}

		private static IEnumerable<string> ToColumns(GroupExportRow row)
		{
			yield return EscapeValue(row.StudyBlockName);
			yield return EscapeValue(row.GroupName);
			yield return row.Capacity?.ToString() ?? string.Empty;
			yield return row.Headcount.ToString();
			yield return EscapeValue(row.LastName);
			yield return EscapeValue(row.FirstName);
		}
	}
}
