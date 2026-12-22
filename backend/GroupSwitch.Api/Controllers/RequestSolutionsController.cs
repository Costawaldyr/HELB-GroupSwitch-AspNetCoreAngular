using GroupSwitch.Api.Dto.ChangeRequests;
using GroupSwitch.Api.Security;
using GroupSwitch.Business.Requests.Interfaces;
using GroupSwitch.Business.Requests.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroupSwitch.Api.Controllers;

// Candidate solutions for one change request: its own target group, and any swap cycle that satisfies it,
// each checked deterministically against the real Hyperplanning timetable, next to the AI's analysis of the
// free-text reason when it is available. Students never reach this route: enforced here, not in the frontend.
[ApiController]
[Route("api/change-requests/{changeRequestId:int}/solutions")]
[Authorize(Policy = Policies.AdminOnly)]
public class RequestSolutionsController : ControllerBase
{
	private readonly ISolutionSearchService _solutionSearchService;

	public RequestSolutionsController(ISolutionSearchService solutionSearchService)
	{
		_solutionSearchService = solutionSearchService;
	}

	[HttpGet]
	[ProducesResponseType(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<CandidateSolutionsResponse>> FindSolutions(int changeRequestId, CancellationToken cancellationToken)
	{
		CandidateSolutionsResult result = await _solutionSearchService.FindCandidateSolutionsAsync(changeRequestId, cancellationToken);

		return Ok(CandidateSolutionsResponse.FromModel(result));
	}
}
