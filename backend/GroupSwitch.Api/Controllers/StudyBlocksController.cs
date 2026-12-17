using GroupSwitch.Api.Dto.student;
using GroupSwitch.Api.Security;
using GroupSwitch.Business.Common.Exceptions;
using GroupSwitch.Business.Users.Exceptions;
using GroupSwitch.Business.Users.Interfaces;
using GroupSwitch.Business.Users.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace GroupSwitch.Api.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	[Authorize(Policy = Policies.AdminOnly)]
	public class StudyBlocksController : ControllerBase
	{
		private const string GetStudyBlockByIdRouteName = "GetStudyBlockById";

		private readonly IStudyBlockService _studyBlockService;

		public StudyBlocksController(IStudyBlockService studyBlockService)
		{
			_studyBlockService = studyBlockService;
		}

		[HttpGet]
		public async Task<ActionResult<IReadOnlyList<StudyBlockResponse>>> GetAll(CancellationToken cancellationToken)
		{
			var studyBlocks = await _studyBlockService.GetAllAsync(cancellationToken);
			return Ok(studyBlocks.Select(StudyBlockResponse.FromEntity).ToList());
		}

		[HttpGet("{id:int}", Name = GetStudyBlockByIdRouteName)]
		public async Task<ActionResult<StudyBlockResponse>> GetById(int id, CancellationToken cancellationToken)
		{
			try
			{
				var studyBlock = await _studyBlockService.GetByIdAsync(id, cancellationToken);
				return Ok(StudyBlockResponse.FromEntity(studyBlock));
			}
			catch (StudyBlockNotFoundException exception)
			{
				return NotFound(new ProblemDetails { Title = exception.Message });
			}
		}

		[HttpPost]
		public async Task<ActionResult<StudyBlockResponse>> Create(StudyBlockRequest request, CancellationToken cancellationToken)
		{
			try
			{
				var studyBlock = await _studyBlockService.CreateAsync(new NewStudyBlock(request.Name), cancellationToken);
				return CreatedAtRoute(GetStudyBlockByIdRouteName, new { id = studyBlock.Id }, StudyBlockResponse.FromEntity(studyBlock));
			}
			catch (DuplicateValueException exception)
			{
				return Conflict(new ProblemDetails { Title = exception.Message });
			}
		}

		[HttpPut("{id:int}")]
		public async Task<IActionResult> Update(int id, StudyBlockRequest request, CancellationToken cancellationToken)
		{
			try
			{
				await _studyBlockService.UpdateAsync(id, new NewStudyBlock(request.Name), cancellationToken);
				return NoContent();
			}
			catch (StudyBlockNotFoundException exception)
			{
				return NotFound(new ProblemDetails { Title = exception.Message });
			}
			catch (DuplicateValueException exception)
			{
				return Conflict(new ProblemDetails { Title = exception.Message });
			}
		}

		[HttpDelete("{id:int}")]
		public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
		{
			try
			{
				await _studyBlockService.DeleteAsync(id, cancellationToken);
				return NoContent();
			}
			catch (StudyBlockNotFoundException exception)
			{
				return NotFound(new ProblemDetails { Title = exception.Message });
			}
			catch (StudyBlockNotEmptyException exception)
			{
				return Conflict(new ProblemDetails { Title = exception.Message });
			}
		}
	}
}
