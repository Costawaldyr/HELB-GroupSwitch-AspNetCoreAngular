using GroupSwitch.Business.AI.Interfaces;
using GroupSwitch.Business.AI.Models;
using GroupSwitch.Business.Requests.Interfaces;
using GroupSwitch.Data.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.AI.Services
{
	public class RequestAnalysisService : IRequestAnalysisService
	{
		private readonly IChangeRequestService _changeRequestService;
		private readonly IRequestAnalyzer _requestAnalyzer;

		public RequestAnalysisService(IChangeRequestService changeRequestService, IRequestAnalyzer requestAnalyzer)
		{
			_changeRequestService = changeRequestService;
			_requestAnalyzer = requestAnalyzer;
		}

		public async Task<RequestAnalysis> AnalyzeAsync(int changeRequestId, CancellationToken cancellationToken)
		{
			ChangeRequest changeRequest = await _changeRequestService.GetByIdAsync(changeRequestId, cancellationToken);

			// Only the free-text reason leaves the application: no name, no student number.
			return await _requestAnalyzer.AnalyzeAsync(changeRequest.Reason, cancellationToken);
		}
	}
}
