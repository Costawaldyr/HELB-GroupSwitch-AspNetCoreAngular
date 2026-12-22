using GroupSwitch.Api.Hubs;
using GroupSwitch.Api.Security;
using GroupSwitch.Business.Assignments.Interfaces;
using GroupSwitch.Business.Requests.Interfaces;
using GroupSwitch.Business.Requests.Models;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using GroupSwitch.Api.Dto.ChangeRequests;
using GroupSwitch.Api.Dto.Me;
using GroupSwitch.Business.Groups.Interfaces;

namespace GroupSwitch.Api.Controllers
{
	// Everything a student can do about their own data. The student is always resolved from the JWT.
	[ApiController]
	[Route("api/me")]
	[Authorize(Policy = Policies.StudentOnly)]
	public class MeController : ControllerBase
	{
		private readonly IStudentService _studentService;
		private readonly IAssignmentService _assignmentService;
		private readonly IStudentGroupService _studentGroupService;
		private readonly IChangeRequestService _changeRequestService;
		private readonly IHubContext<NotificationsHub> _hubContext;

		public MeController(
			IStudentService studentService,
			IAssignmentService assignmentService,
			IStudentGroupService studentGroupService,
			IChangeRequestService changeRequestService,
			IHubContext<NotificationsHub> hubContext)
		{
			_studentService = studentService;
			_assignmentService = assignmentService;
			_studentGroupService = studentGroupService;
			_changeRequestService = changeRequestService;
			_hubContext = hubContext;
		}

		[HttpGet("assignments")]
		public async Task<ActionResult<IReadOnlyList<MyAssignmentResponse>>> GetAssignments(CancellationToken cancellationToken)
		{
			Student? student = await FindCurrentStudentAsync(cancellationToken);
			if (student is null)
			{
				return Forbid();
			}

			IReadOnlyList<Assignment> assignments = await _assignmentService.GetByStudentAsync(student.Id, cancellationToken);

			return Ok(assignments.Select(MyAssignmentResponse.FromEntity).ToList());
		}

		[HttpGet("study-blocks/{studyBlockId:int}/groups")]
		public async Task<ActionResult<IReadOnlyList<MyGroupOptionResponse>>> GetGroupsOfMyBlock(int studyBlockId, CancellationToken cancellationToken)
		{
			Student? student = await FindCurrentStudentAsync(cancellationToken);
			if (student is null)
			{
				return Forbid();
			}

			IReadOnlyList<Assignment> assignments = await _assignmentService.GetByStudentAsync(student.Id, cancellationToken);
			if (!assignments.Any(assignment => assignment.StudyBlockId == studyBlockId))
			{
				return Forbid();
			}

			IReadOnlyList<StudentGroup> groups = await _studentGroupService.GetByStudyBlockAsync(studyBlockId, cancellationToken);

			return Ok(groups.Select(MyGroupOptionResponse.FromEntity).ToList());
		}

		[HttpGet("requests")]
		public async Task<ActionResult<IReadOnlyList<ChangeRequestResponse>>> GetRequests(CancellationToken cancellationToken)
		{
			Student? student = await FindCurrentStudentAsync(cancellationToken);
			if (student is null)
			{
				return Forbid();
			}

			IReadOnlyList<ChangeRequest> requests = await _changeRequestService.GetByStudentAsync(student.Id, cancellationToken);

			return Ok(requests.Select(ChangeRequestResponse.FromEntity).ToList());
		}

		[HttpPost("requests")]
		[ProducesResponseType(StatusCodes.Status201Created)]
		public async Task<ActionResult<ChangeRequestResponse>> CreateRequest([FromBody] CreateMyChangeRequestRequest request, CancellationToken cancellationToken)
		{
			Student? student = await FindCurrentStudentAsync(cancellationToken);
			if (student is null)
			{
				return Forbid();
			}

			NewChangeRequest newChangeRequest = new(student.Id, request.StudyBlockId, request.TargetGroupId, request.Reason);
			ChangeRequest changeRequest = await _changeRequestService.CreateAsync(newChangeRequest, cancellationToken);
			await NotifyAsync(student.Id, changeRequest.Id, cancellationToken);

			return StatusCode(StatusCodes.Status201Created, ChangeRequestResponse.FromEntity(changeRequest));
		}

		[HttpPost("requests/{changeRequestId:int}/cancel")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		public async Task<IActionResult> CancelRequest(int changeRequestId, CancellationToken cancellationToken)
		{
			Student? student = await FindCurrentStudentAsync(cancellationToken);
			if (student is null)
			{
				return Forbid();
			}

			await _changeRequestService.CancelAsync(student.Id, changeRequestId, cancellationToken);
			await NotifyAsync(student.Id, changeRequestId, cancellationToken);

			return NoContent();
		}

		private Task NotifyAsync(int studentId, int changeRequestId, CancellationToken cancellationToken)
		{
			return _hubContext.Clients
				.Groups(NotificationsHub.AdminsGroup, NotificationsHub.StudentGroup(studentId))
				.SendAsync(NotificationsHub.RequestsChangedEvent, changeRequestId, cancellationToken);
		}

		private async Task<Student?> FindCurrentStudentAsync(CancellationToken cancellationToken)
		{
			string? userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
			if (!Guid.TryParse(userIdClaim, out Guid userId))
			{
				return null;
			}

			return await _studentService.GetByUserIdAsync(userId, cancellationToken);
		}
	}
}
