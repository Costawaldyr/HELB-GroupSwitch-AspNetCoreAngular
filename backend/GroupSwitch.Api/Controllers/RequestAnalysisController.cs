using GroupSwitch.Api.Dto.ChangeRequests;
using GroupSwitch.Api.Security;
using GroupSwitch.Business.AI.Interfaces;
using GroupSwitch.Business.AI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroupSwitch.Api.Controllers;

// AI help for the coordinator. Students never reach this route: the policy is enforced here, not in the frontend.
[ApiController]
[Route("api/change-requests/{changeRequestId:int}/analysis")]
[Authorize(Policy = Policies.AdminOnly)]
public class RequestAnalysisController : ControllerBase
{
	private readonly IRequestAnalysisService _requestAnalysisService;

	public RequestAnalysisController(IRequestAnalysisService requestAnalysisService)
	{
		_requestAnalysisService = requestAnalysisService;
	}

	[HttpPost]
	[ProducesResponseType(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	[ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
	public async Task<ActionResult<RequestAnalysisResponse>> Analyze(int changeRequestId, CancellationToken cancellationToken)
	{
		RequestAnalysis analysis = await _requestAnalysisService.AnalyzeAsync(changeRequestId, cancellationToken);

		return Ok(RequestAnalysisResponse.FromModel(analysis));
	}
}
