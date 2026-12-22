using GroupSwitch.Api.Mapping;
using GroupSwitch.Api.Security;
using GroupSwitch.Business.Assignments.Interfaces;
using GroupSwitch.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using GroupSwitch.Api.Dto.Assignments;

namespace GroupSwitch.Api.Controllers
{
	[ApiController]
	[Route("api/students/{studentId:int}/assignments")]
	[Authorize(Policy = Policies.AdminOnly)]
	public class AssignmentsController : ControllerBase
	{
		private readonly IAssignmentService _assignmentService;
		private readonly AssignmentMapper _assignmentMapper;

		public AssignmentsController(IAssignmentService assignmentService, AssignmentMapper assignmentMapper)
		{
			_assignmentService = assignmentService;
			_assignmentMapper = assignmentMapper;
		}

		[HttpGet]
		[ProducesResponseType<IReadOnlyList<AssignmentResponse>>(StatusCodes.Status200OK)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		public async Task<ActionResult<IReadOnlyList<AssignmentResponse>>> GetByStudent(int studentId, CancellationToken cancellationToken)
		{
			IReadOnlyList<Assignment> assignments = await _assignmentService.GetByStudentAsync(studentId, cancellationToken);
			return Ok(_assignmentMapper.ToResponses(assignments));
		}

		[HttpPut("{studyBlockId:int}")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType(StatusCodes.Status400BadRequest)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		[ProducesResponseType(StatusCodes.Status409Conflict)]
		public async Task<IActionResult> Update(int studentId, int studyBlockId, UpdateAssignmentRequest request, CancellationToken cancellationToken)
		{
			await _assignmentService.UpdateAsync(studentId, studyBlockId, request.StudentGroupId, cancellationToken);
			return NoContent();
		}

		[HttpDelete("{studyBlockId:int}")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		public async Task<IActionResult> Delete(int studentId, int studyBlockId, CancellationToken cancellationToken)
		{
			await _assignmentService.DeleteAsync(studentId, studyBlockId, cancellationToken);
			return NoContent();
		}
	}
}