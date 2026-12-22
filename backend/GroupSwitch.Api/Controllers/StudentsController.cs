using GroupSwitch.Api.Mapping;
using GroupSwitch.Api.Security;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using GroupSwitch.Api.Dto.Common;
using GroupSwitch.Api.Dto.Students;

namespace GroupSwitch.Api.Controllers
{
	[ApiController]
	[Route("api/students")]
	[Authorize(Policy = Policies.AdminOnly)]
	public class StudentsController : ControllerBase
	{
		private const string GetStudentByIdRouteName = "GetStudentById";

		private readonly IStudentService _studentService;
		private readonly StudentMapper _studentMapper;

		public StudentsController(IStudentService studentService, StudentMapper studentMapper)
		{
			_studentService = studentService;
			_studentMapper = studentMapper;
		}

		[HttpGet]
		[ProducesResponseType<PagedResponse<StudentResponse>>(StatusCodes.Status200OK)]
		public async Task<ActionResult<PagedResponse<StudentResponse>>> GetPage([FromQuery] StudentListQuery query, CancellationToken cancellationToken)
		{
			PagedResult<Student> result = await _studentService.GetPageAsync(query.ToFilter(), query.ToPageRequest(), cancellationToken);
			return Ok(_studentMapper.ToPagedResponse(result, query));
		}

		[HttpGet("{id:int}", Name = GetStudentByIdRouteName)]
		[ProducesResponseType<StudentResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		public async Task<ActionResult<StudentResponse>> GetById(int id, CancellationToken cancellationToken)
		{
			Student student = await _studentService.GetByIdAsync(id, cancellationToken);
			return Ok(_studentMapper.ToResponse(student));
		}

		[HttpPost]
		[ProducesResponseType<StudentResponse>(StatusCodes.Status201Created)]
		[ProducesResponseType(StatusCodes.Status400BadRequest)]
		[ProducesResponseType(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<StudentResponse>> Create(CreateStudentRequest request, CancellationToken cancellationToken)
		{
			Student student = await _studentService.CreateAsync(_studentMapper.ToNewStudent(request), cancellationToken);
			return CreatedAtRoute(GetStudentByIdRouteName, new { id = student.Id }, _studentMapper.ToResponse(student));
		}

		[HttpPut("{id:int}")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType(StatusCodes.Status400BadRequest)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		[ProducesResponseType(StatusCodes.Status409Conflict)]
		public async Task<IActionResult> Update(int id, UpdateStudentRequest request, CancellationToken cancellationToken)
		{
			await _studentService.UpdateAsync(id, _studentMapper.ToStudentUpdate(request), cancellationToken);
			return NoContent();
		}

		[HttpDelete("{id:int}")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
		{
			await _studentService.DeleteAsync(id, cancellationToken);
			return NoContent();
		}
	}
}