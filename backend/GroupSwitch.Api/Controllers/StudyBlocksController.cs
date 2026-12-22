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
	[Route("api/blocks")]
	[ApiController]
	[Authorize(Policy = Policies.AdminOnly)]
	public class StudyBlocksController : ControllerBase
	{
		private const string GetStudyBlockByIdRouteName = "GetStudyBlockById";

		private readonly IStudyBlockService _studyBlockService;
		private readonly StudyBlockMapper _studyBlockMapper;

		public StudyBlocksController(IStudyBlockService studyBlockService, StudyBlockMapper studyBlockMapper)
		{
			_studyBlockService = studyBlockService;
			_studyBlockMapper = studyBlockMapper;
		}

		[HttpGet]
		[ProducesResponseType<IReadOnlyList<StudyBlockResponse>>(StatusCodes.Status200OK)]
		public async Task<ActionResult<IReadOnlyList<StudyBlockResponse>>> GetAll(CancellationToken cancellationToken)
		{
			IReadOnlyList<StudyBlock> studyBlocks = await _studyBlockService.GetAllAsync(cancellationToken);
			return Ok(_studyBlockMapper.ToResponses(studyBlocks));
		}

		[HttpGet("{id:int}", Name = GetStudyBlockByIdRouteName)]
		[ProducesResponseType<StudyBlockResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		public async Task<ActionResult<StudyBlockResponse>> GetById(int id, CancellationToken cancellationToken)
		{
			StudyBlock studyBlock = await _studyBlockService.GetByIdAsync(id, cancellationToken);
			return Ok(_studyBlockMapper.ToResponse(studyBlock));
		}

		[HttpPost]
		[ProducesResponseType<StudyBlockResponse>(StatusCodes.Status201Created)]
		[ProducesResponseType(StatusCodes.Status400BadRequest)]
		[ProducesResponseType(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<StudyBlockResponse>> Create(StudyBlockRequest request, CancellationToken cancellationToken)
		{
			StudyBlock studyBlock = await _studyBlockService.CreateAsync(_studyBlockMapper.ToNewStudyBlock(request), cancellationToken);
			return CreatedAtRoute(GetStudyBlockByIdRouteName, new { id = studyBlock.Id }, _studyBlockMapper.ToResponse(studyBlock));
		}

		[HttpPut("{id:int}")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		[ProducesResponseType(StatusCodes.Status409Conflict)]
		public async Task<IActionResult> Update(int id, StudyBlockRequest request, CancellationToken cancellationToken)
		{
			await _studyBlockService.UpdateAsync(id, _studyBlockMapper.ToNewStudyBlock(request), cancellationToken);
			return NoContent();
		}

		[HttpDelete("{id:int}")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		[ProducesResponseType(StatusCodes.Status409Conflict)]
		public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
		{
			await _studyBlockService.DeleteAsync(id, cancellationToken);
			return NoContent();
		}
	}
}