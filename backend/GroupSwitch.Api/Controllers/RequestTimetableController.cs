using GroupSwitch.Api.Dto.ChangeRequests;
using GroupSwitch.Api.Security;
using GroupSwitch.Business.Timetable.Interfaces;
using GroupSwitch.Business.Timetable.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroupSwitch.Api.Controllers;

[ApiController]
[Route("api/change-requests/{changeRequestId:int}/timetable-check")]
[Authorize(Policy = Policies.AdminOnly)]
public class RequestTimetableController : ControllerBase
{
	private readonly ITimetableCheckService _timetableCheckService;

	public RequestTimetableController(ITimetableCheckService timetableCheckService)
	{
		_timetableCheckService = timetableCheckService;
	}

	// Read-only and computed by C# rules from the imported Hyperplanning timetables.
	[HttpGet]
	[ProducesResponseType(StatusCodes.Status200OK)]
	public async Task<ActionResult<RequestTimetableResponse>> Check(int changeRequestId, CancellationToken cancellationToken)
	{
		RequestTimetableCheck result = await _timetableCheckService.CheckChangeRequestAsync(changeRequestId, cancellationToken);

		return Ok(RequestTimetableResponse.FromModel(result));
	}
}
