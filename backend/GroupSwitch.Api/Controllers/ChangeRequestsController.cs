using GroupSwitch.Api.Hubs;
using GroupSwitch.Api.Security;
using GroupSwitch.Business.Requests.Interfaces;
using GroupSwitch.Business.Requests.Models;
using GroupSwitch.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using GroupSwitch.Api.Dto.ChangeRequests;

namespace GroupSwitch.Api.Controllers;

[ApiController]
[Route("api/change-requests")]
[Authorize(Policy = Policies.AdminOnly)]
public class ChangeRequestsController : ControllerBase
{
	private readonly IChangeRequestService _changeRequestService;
	private readonly IHubContext<NotificationsHub> _hubContext;

	public ChangeRequestsController(IChangeRequestService changeRequestService, IHubContext<NotificationsHub> hubContext)
	{
		_changeRequestService = changeRequestService;
		_hubContext = hubContext;
	}

	[HttpGet]
	[ProducesResponseType(StatusCodes.Status200OK)]
	public async Task<ActionResult<IReadOnlyList<ChangeRequestResponse>>> GetPending(CancellationToken cancellationToken)
	{
		IReadOnlyList<ChangeRequest> changeRequests = await _changeRequestService.GetPendingAsync(cancellationToken);

		return Ok(changeRequests.Select(ChangeRequestResponse.FromEntity).ToList());
	}

	[HttpPost]
	[ProducesResponseType(StatusCodes.Status201Created)]
	public async Task<ActionResult<ChangeRequestResponse>> Create([FromBody] CreateChangeRequestRequest request,CancellationToken cancellationToken)
	{
		NewChangeRequest newChangeRequest = new(
			request.StudentId,
			request.StudyBlockId,
			request.TargetGroupId,
			request.Reason
		);

		ChangeRequest changeRequest = await _changeRequestService.CreateAsync(newChangeRequest, cancellationToken);
		await NotifyAsync(changeRequest.Id, cancellationToken);

		return StatusCode(StatusCodes.Status201Created, ChangeRequestResponse.FromEntity(changeRequest));
	}

	[HttpGet("by-student/{studentId:int}")]
	[ProducesResponseType(StatusCodes.Status200OK)]
	public async Task<ActionResult<IReadOnlyList<ChangeRequestResponse>>> GetByStudent(int studentId, CancellationToken cancellationToken)
	{
		IReadOnlyList<ChangeRequest> changeRequests = await _changeRequestService.GetByStudentAsync(studentId, cancellationToken);

		return Ok(changeRequests.Select(ChangeRequestResponse.FromEntity).ToList());
	}

	[HttpPost("{changeRequestId:int}/approve")]
	public async Task<IActionResult> Approve(int changeRequestId, CancellationToken cancellationToken)
	{
		await _changeRequestService.ApproveAsync(changeRequestId, cancellationToken);
		await NotifyAsync(changeRequestId, cancellationToken);

		return NoContent();
	}

	[HttpPost("{changeRequestId:int}/reject")]
	public async Task<IActionResult> Reject(int changeRequestId, CancellationToken cancellationToken)
	{
		await _changeRequestService.RejectAsync(changeRequestId, cancellationToken);
		await NotifyAsync(changeRequestId, cancellationToken);

		return NoContent();
	}

	private async Task NotifyAsync(int changeRequestId, CancellationToken cancellationToken)
	{
		ChangeRequest changeRequest = await _changeRequestService.GetByIdAsync(changeRequestId, cancellationToken);

		await _hubContext.Clients
			.Groups(NotificationsHub.AdminsGroup, NotificationsHub.StudentGroup(changeRequest.StudentId))
			.SendAsync(NotificationsHub.RequestsChangedEvent, changeRequestId, cancellationToken);
	}
}
