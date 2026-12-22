using GroupSwitch.Business.FileManager.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.FileManager.Interfaces
{
	public interface IFileManagerService
	{
		Task<CsvImportReport> ImportStudentsAsync(Stream csvStream, CancellationToken cancellationToken);
		Task<CsvImportReport> ImportGroupsAsync(Stream csvStream, CancellationToken cancellationToken);
		Task<CsvImportReport> ImportAssignmentsAsync(Stream csvStream, CancellationToken cancellationToken);
		Task<byte[]> ExportGroupsCsvAsync(int? studyBlockId, int? studentGroupId, CancellationToken cancellationToken);
		Task<byte[]> ExportGroupsPdfAsync(int? studyBlockId, int? studentGroupId, CancellationToken cancellationToken);
	}
}
