using GroupSwitch.Api.Dto.Swaps;
using GroupSwitch.Api.Hubs;
using GroupSwitch.Api.Security;
using GroupSwitch.Business.Swaps.Interfaces;
using GroupSwitch.Business.Swaps.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace GroupSwitch.Api.Controllers;

[ApiController]
[Route("api/swaps")]
[Authorize(Policy = Policies.AdminOnly)]
public class SwapsController : ControllerBase
{
	private readonly ISwapService _swapService;
	private readonly IHubContext<NotificationsHub> _hubContext;

	public SwapsController(ISwapService swapService, IHubContext<NotificationsHub> hubContext)
	{
		_swapService = swapService;
		_hubContext = hubContext;
	}

	[HttpGet("proposals")]
	[ProducesResponseType(StatusCodes.Status200OK)]
	public async Task<ActionResult<IReadOnlyList<SwapProposalResponse>>> GetProposals(CancellationToken cancellationToken)
	{
		IReadOnlyList<SwapProposal> proposals = await _swapService.FindProposalsAsync(cancellationToken);

		return Ok(proposals.Select(SwapProposalResponse.FromModel).ToList());
	}

	[HttpPost("apply")]
	[ProducesResponseType(StatusCodes.Status204NoContent)]
	public async Task<IActionResult> Apply([FromBody] ApplySwapRequest request, CancellationToken cancellationToken)
	{
		IReadOnlyList<int> studentIds = await _swapService.ApplyAsync(request.ChangeRequestIds, cancellationToken);

		// Sent only after the transaction succeeded, to the admins and to the students concerned.
		string[] recipients = studentIds
			.Select(NotificationsHub.StudentGroup)
			.Append(NotificationsHub.AdminsGroup)
			.ToArray();

		await _hubContext.Clients
			.Groups(recipients)
			.SendAsync(NotificationsHub.RequestsChangedEvent, request.ChangeRequestIds[0], cancellationToken);

		return NoContent();
	}
}
