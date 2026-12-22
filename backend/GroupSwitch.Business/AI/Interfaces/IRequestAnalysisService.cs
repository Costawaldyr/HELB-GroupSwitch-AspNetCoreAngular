using GroupSwitch.Business.AI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.AI.Interfaces
{
	public interface IRequestAnalysisService
	{
		Task<RequestAnalysis> AnalyzeAsync(int changeRequestId, CancellationToken cancellationToken);
	}
}
