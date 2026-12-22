using GroupSwitch.Api.Security;
using GroupSwitch.Business.FileManager.Interfaces;
using GroupSwitch.Business.FileManager.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace GroupSwitch.Api.Controllers
{
	[ApiController]
	[Route("api/files/students")]
	[Authorize(Policy = Policies.AdminOnly)]
	public class StudentFilesController : ControllerBase
	{
		private const string CsvExtension = ".csv";
		private const string CsvContentType = "text/csv";
		private const string PdfContentType = "application/pdf";
		private const string CsvFileName = "groupswitch-groups.csv";
		private const string PdfFileName = "groupswitch-groups.pdf";
		private const string InvalidFileMessage = "Please send a non-empty .csv file.";
		private const long MaximumImportBytes = 5 * 1024 * 1024;

		private readonly IFileManagerService fileManagerService;

		public StudentFilesController(IFileManagerService fileManagerService)
		{
			this.fileManagerService = fileManagerService;
		}

		[HttpPost("import")]
		[Consumes("multipart/form-data")]
		[RequestSizeLimit(MaximumImportBytes)]
		public async Task<ActionResult<CsvImportReport>> Import(IFormFile file, CancellationToken cancellationToken)
		{
			return await ImportCsvAsync(file, fileManagerService.ImportStudentsAsync, cancellationToken);
		}

		[HttpPost("~/api/files/groups/import")]
		[Consumes("multipart/form-data")]
		[RequestSizeLimit(MaximumImportBytes)]
		public async Task<ActionResult<CsvImportReport>> ImportGroups(IFormFile file, CancellationToken cancellationToken)
		{
			return await ImportCsvAsync(file, fileManagerService.ImportGroupsAsync, cancellationToken);
		}

		[HttpPost("~/api/files/assignments/import")]
		[Consumes("multipart/form-data")]
		[RequestSizeLimit(MaximumImportBytes)]
		public async Task<ActionResult<CsvImportReport>> ImportAssignments(IFormFile file, CancellationToken cancellationToken)
		{
			return await ImportCsvAsync(file, fileManagerService.ImportAssignmentsAsync, cancellationToken);
		}

		private async Task<ActionResult<CsvImportReport>> ImportCsvAsync(IFormFile file, Func<Stream, CancellationToken, Task<CsvImportReport>> import, CancellationToken cancellationToken)
		{
			if (file.Length == 0 || !string.Equals(Path.GetExtension(file.FileName), CsvExtension, StringComparison.OrdinalIgnoreCase))
			{
				return BadRequest(InvalidFileMessage);
			}

			await using Stream csvStream = file.OpenReadStream();
			CsvImportReport report = await import(csvStream, cancellationToken);

			return Ok(report);
		}

		[HttpGet("export/csv")]
		public async Task<IActionResult> ExportCsv([FromQuery] int? studyBlockId, [FromQuery] int? studentGroupId, CancellationToken cancellationToken)
		{
			byte[] content = await fileManagerService.ExportGroupsCsvAsync(studyBlockId, studentGroupId, cancellationToken);

			return File(content, CsvContentType, CsvFileName);
		}

		[HttpGet("export/pdf")]
		public async Task<IActionResult> ExportPdf([FromQuery] int? studyBlockId, [FromQuery] int? studentGroupId, CancellationToken cancellationToken)
		{
			byte[] content = await fileManagerService.ExportGroupsPdfAsync(studyBlockId, studentGroupId, cancellationToken);

			return File(content, PdfContentType, PdfFileName);
		}
	}
}
