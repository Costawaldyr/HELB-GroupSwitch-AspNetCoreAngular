using GroupSwitch.Business.Requests.Models;
using GroupSwitch.Data.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Requests.Interfaces
{

	public interface IChangeRequestService
	{
		Task<ChangeRequest> CreateAsync(NewChangeRequest newChangeRequest, CancellationToken cancellationToken);
		Task<IReadOnlyList<ChangeRequest>> GetPendingAsync(CancellationToken cancellationToken);
		Task<IReadOnlyList<ChangeRequest>> GetByStudentAsync(int studentId, CancellationToken cancellationToken);
		Task CancelAsync(int studentId, int changeRequestId, CancellationToken cancellationToken);
		Task ApproveAsync(int changeRequestId, CancellationToken cancellationToken);
		Task RejectAsync(int changeRequestId, CancellationToken cancellationToken);
		Task<ChangeRequest> GetByIdAsync(int changeRequestId, CancellationToken cancellationToken);
	}
}
