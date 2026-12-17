using GroupSwitch.Api.Dto;
using GroupSwitch.Api.Dto.student;
using GroupSwitch.Api.Security;
using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Business.Users.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroupSwitch.Api.Controllers
{

	[ApiController]
	[Route("api/students")]
	[Authorize(Policy = Policies.AdminOnly)]
	public class StudentsController : ControllerBase
	{
		private const string GetStudentByIdRouteName = "GetStudentById";

		private readonly IStudentService _studentService;

		public StudentsController(IStudentService studentService)
		{
			_studentService = studentService;
		}

		[HttpGet]
		[ProducesResponseType<PagedResponse<StudentResponse>>(StatusCodes.Status200OK)]
		public async Task<ActionResult<PagedResponse<StudentResponse>>> GetPage([FromQuery] StudentListQuery query, CancellationToken cancellationToken)
		{
			var result = await _studentService.GetPageAsync(query.ToFilter(), query.ToPageRequest(), cancellationToken);
			var items = result.Items.Select(StudentResponse.FromEntity).ToList();

			return Ok(new PagedResponse<StudentResponse>(items, result.TotalCount, query.Page, query.PageSize));
		}

		[HttpGet("{id:int}", Name = GetStudentByIdRouteName)]
		[ProducesResponseType<StudentResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		public async Task<ActionResult<StudentResponse>> GetById(int id, CancellationToken cancellationToken)
		{
			try
			{
				var student = await _studentService.GetByIdAsync(id, cancellationToken);
				return Ok(StudentResponse.FromEntity(student));
			}
			catch (StudentNotFoundException exception)
			{
				return NotFound(new ProblemDetails { Title = exception.Message });
			}
		}

		[HttpPost]
		[ProducesResponseType<StudentResponse>(StatusCodes.Status201Created)]
		[ProducesResponseType(StatusCodes.Status400BadRequest)]
		[ProducesResponseType(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<StudentResponse>> Create(CreateStudentRequest request, CancellationToken cancellationToken)
		{
			try
			{
				var newStudent = new NewStudent(
					request.StudentNumber,
					request.Username,
					request.Email,
					request.FirstName,
					request.LastName,
					request.Password);

				var student = await _studentService.CreateAsync(newStudent, cancellationToken);
				return CreatedAtRoute(GetStudentByIdRouteName, new { id = student.Id }, StudentResponse.FromEntity(student));
			}
			catch (DuplicateValueException exception)
			{
				return Conflict(new ProblemDetails { Title = exception.Message });
			}
		}

		[HttpPut("{id:int}")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		[ProducesResponseType(StatusCodes.Status409Conflict)]
		public async Task<IActionResult> Update(int id, UpdateStudentRequest request, CancellationToken cancellationToken)
		{
			try
			{
				var update = new StudentUpdate(request.StudentNumber, request.Email, request.FirstName, request.LastName);
				await _studentService.UpdateAsync(id, update, cancellationToken);
				return NoContent();
			}
			catch (StudentNotFoundException exception)
			{
				return NotFound(new ProblemDetails { Title = exception.Message });
			}
			catch (DuplicateValueException exception)
			{
				return Conflict(new ProblemDetails { Title = exception.Message });
			}
		}

		[HttpDelete("{id:int}")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
		{
			try
			{
				await _studentService.DeleteAsync(id, cancellationToken);
				return NoContent();
			}
			catch (StudentNotFoundException exception)
			{
				return NotFound(new ProblemDetails { Title = exception.Message });
			}
		}
	}
}
