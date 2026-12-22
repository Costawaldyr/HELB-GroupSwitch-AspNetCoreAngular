using GroupSwitch.Business.FileManager.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GroupSwitch.Business.FileManager.Pdf
{
	public class StudentPdfWriter
	{
		private const string Title = "GroupSwitch — Groups and students";
		private const float PageMarginCentimetres = 1.5f;
		private const float TitleFontSize = 16;
		private const float TableFontSize = 10;

		private static readonly string[] HeaderTitles = ["Block", "Group", "Capacity", "Headcount", "Last name", "First name"];
		private static readonly float[] ColumnWeights = [2, 2, 1, 1, 3, 3];

		// QuestPDF refuses to generate a document until a license type is chosen; the Community license is free for education use.
		static StudentPdfWriter()
		{
			QuestPDF.Settings.License = LicenseType.Community;
		}

		public byte[] Write(IReadOnlyList<GroupExportRow> rows)
		{
			return Document.Create(container =>
			{
				container.Page(page =>
				{
					page.Size(PageSizes.A4.Landscape());
					page.Margin(PageMarginCentimetres, Unit.Centimetre);
					page.DefaultTextStyle(style => style.FontSize(TableFontSize));

					page.Header().Text(Title).SemiBold().FontSize(TitleFontSize);

					page.Content().Table(table =>
					{
						table.ColumnsDefinition(columns =>
						{
							foreach (float weight in ColumnWeights)
							{
								columns.RelativeColumn(weight);
							}
						});

						table.Header(header =>
						{
							foreach (string title in HeaderTitles)
							{
								header.Cell().Text(title).SemiBold();
							}
						});

						foreach (GroupExportRow row in rows)
						{
							foreach (string value in ToValues(row))
							{
								table.Cell().Text(value);
							}
						}
					});

					page.Footer().AlignRight().Text(text =>
					{
						text.Span("Page ");
						text.CurrentPageNumber();
					});
				});
			}).GeneratePdf();
		}

		private static IEnumerable<string> ToValues(GroupExportRow row)
		{
			yield return row.StudyBlockName;
			yield return row.GroupName;
			yield return row.Capacity?.ToString() ?? string.Empty;
			yield return row.Headcount.ToString();
			yield return row.LastName;
			yield return row.FirstName;
		}
	}
}
