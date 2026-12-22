using GroupSwitch.Api.Mapping;
using GroupSwitch.Api.Security;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using GroupSwitch.Api.Dto.Groups;
using GroupSwitch.Business.Groups.Interfaces;

namespace GroupSwitch.Api.Controllers
{
	[ApiController]
	[Route("api/student-groups")]
	[Authorize(Policy = Policies.AdminOnly)]
	public class StudentGroupsController : ControllerBase
	{
		private const string GetStudentGroupByIdRouteName = "GetStudentGroupById";

		private readonly IStudentGroupService _studentGroupService;
		private readonly StudentGroupMapper _studentGroupMapper;

		public StudentGroupsController(IStudentGroupService studentGroupService, StudentGroupMapper studentGroupMapper)
		{
			_studentGroupService = studentGroupService;
			_studentGroupMapper = studentGroupMapper;
		}

		[HttpGet]
		[ProducesResponseType<IReadOnlyList<StudentGroupResponse>>(StatusCodes.Status200OK)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		public async Task<ActionResult<IReadOnlyList<StudentGroupResponse>>> GetByStudyBlock([FromQuery] int studyBlockId, CancellationToken cancellationToken)
		{
			IReadOnlyList<StudentGroup> studentGroups = await _studentGroupService.GetByStudyBlockAsync(studyBlockId, cancellationToken);
			return Ok(_studentGroupMapper.ToResponses(studentGroups));
		}

		[HttpGet("{id:int}", Name = GetStudentGroupByIdRouteName)]
		[ProducesResponseType<StudentGroupResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		public async Task<ActionResult<StudentGroupResponse>> GetById(int id, CancellationToken cancellationToken)
		{
			StudentGroup studentGroup = await _studentGroupService.GetByIdAsync(id, cancellationToken);
			return Ok(_studentGroupMapper.ToResponse(studentGroup));
		}

		[HttpPost]
		[ProducesResponseType<StudentGroupResponse>(StatusCodes.Status201Created)]
		[ProducesResponseType(StatusCodes.Status400BadRequest)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		[ProducesResponseType(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<StudentGroupResponse>> Create(CreateStudentGroupRequest request, CancellationToken cancellationToken)
		{
			StudentGroup studentGroup = await _studentGroupService.CreateAsync(_studentGroupMapper.ToNewStudentGroup(request), cancellationToken);
			return CreatedAtRoute(
				GetStudentGroupByIdRouteName, 
				new { id = studentGroup.Id }, 
				_studentGroupMapper.ToResponse(studentGroup)
			);
		}

		[HttpPut("{id:int}")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType(StatusCodes.Status400BadRequest)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		[ProducesResponseType(StatusCodes.Status409Conflict)]
		public async Task<IActionResult> Update(int id, UpdateStudentGroupRequest request, CancellationToken cancellationToken)
		{
			await _studentGroupService.UpdateAsync(id, _studentGroupMapper.ToStudentGroupUpdate(request), cancellationToken);
			return NoContent();
		}

		[HttpDelete("{id:int}")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		[ProducesResponseType(StatusCodes.Status409Conflict)]
		public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
		{
			await _studentGroupService.DeleteAsync(id, cancellationToken);
			return NoContent();
		}
	}
}