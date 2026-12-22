using GroupSwitch.Api.Dto.Distribution;
using GroupSwitch.Api.Hubs;
using GroupSwitch.Api.Security;
using GroupSwitch.Business.Distribution.Interfaces;
using GroupSwitch.Business.Distribution.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroupSwitch.Api.Controllers;

// First distribution of the students without any assignment into the groups of a block. Admin only.
[ApiController]
[Route("api/distribution")]
[Authorize(Policy = Policies.AdminOnly)]
public class DistributionController : ControllerBase
{
	private readonly IDistributionService _distributionService;

	public DistributionController(IDistributionService distributionService)
	{
		_distributionService = distributionService;
	}

	[HttpPost("preview")]
	[ProducesResponseType(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<DistributionPlanResponse>> Preview([FromBody] PreviewDistributionRequest request, CancellationToken cancellationToken)
	{
		DistributionPlan plan = await _distributionService.PreviewAsync(request.StudyBlockId, request.Seed, cancellationToken);

		return Ok(DistributionPlanResponse.FromModel(plan));
	}

	[HttpPost("apply")]
	[ProducesResponseType(StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<ActionResult<DistributionPlanResponse>> Apply([FromBody] ApplyDistributionRequest request, CancellationToken cancellationToken)
	{
		DistributionPlan plan = await _distributionService.ApplyAsync(request.StudyBlockId, request.Seed, cancellationToken);

		return Ok(DistributionPlanResponse.FromModel(plan));
	}
}
