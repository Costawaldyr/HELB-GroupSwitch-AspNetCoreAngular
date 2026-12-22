using GroupSwitch.Business.AI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.AI.Interfaces
{
	public interface IRequestAnalyzer
	{
		// Throws AiAnalysisUnavailableException when no usable analysis can be produced.
		Task<RequestAnalysis> AnalyzeAsync(string requestText, CancellationToken cancellationToken);
	}
}
