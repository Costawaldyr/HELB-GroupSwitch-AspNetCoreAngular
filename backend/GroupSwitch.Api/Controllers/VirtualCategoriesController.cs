using GroupSwitch.Api.Security;
using GroupSwitch.Business.Categories.Interfaces;
using GroupSwitch.Business.Categories.Models;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using GroupSwitch.Api.Dto.Categories;

namespace GroupSwitch.Api.Controllers
{
	// Virtual categories describe students administratively; they never replace real assignments.
	[ApiController]
	[Route("api/categories")]
	[Authorize(Policy = Policies.AdminOnly)]
	public class VirtualCategoriesController : ControllerBase
	{
		private const int NewCategoryStudentCount = 0;

		private readonly IVirtualCategoryService _categoryService;

		public VirtualCategoriesController(IVirtualCategoryService categoryService)
		{
			_categoryService = categoryService;
		}

		[HttpGet]
		[ProducesResponseType<IReadOnlyList<VirtualCategoryDetailResponse>>(StatusCodes.Status200OK)]
		public async Task<ActionResult<IReadOnlyList<VirtualCategoryDetailResponse>>> GetAll(CancellationToken cancellationToken)
		{
			IReadOnlyList<VirtualCategorySummary> summaries = await _categoryService.GetAllAsync(cancellationToken);

			return Ok(summaries.Select(VirtualCategoryDetailResponse.FromSummary).ToList());
		}

		[HttpPost]
		[ProducesResponseType<VirtualCategoryDetailResponse>(StatusCodes.Status201Created)]
		[ProducesResponseType(StatusCodes.Status400BadRequest)]
		[ProducesResponseType(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<VirtualCategoryDetailResponse>> Create(CreateVirtualCategoryRequest request, CancellationToken cancellationToken)
		{
			VirtualCategory category = await _categoryService.CreateAsync(new NewVirtualCategory(request.Code, request.Name), cancellationToken);

			return StatusCode(StatusCodes.Status201Created, VirtualCategoryDetailResponse.FromEntity(category, NewCategoryStudentCount));
		}

		[HttpPut("{id:int}")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		public async Task<IActionResult> Update(int id, UpdateVirtualCategoryRequest request, CancellationToken cancellationToken)
		{
			await _categoryService.UpdateNameAsync(id, request.Name, cancellationToken);

			return NoContent();
		}

		[HttpDelete("{id:int}")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		[ProducesResponseType(StatusCodes.Status409Conflict)]
		public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
		{
			await _categoryService.DeleteAsync(id, cancellationToken);

			return NoContent();
		}

		[HttpPut("~/api/students/{studentId:int}/categories")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType(StatusCodes.Status404NotFound)]
		public async Task<IActionResult> SetStudentCategories(int studentId, SetStudentCategoriesRequest request, CancellationToken cancellationToken)
		{
			await _categoryService.SetStudentCategoriesAsync(studentId, request.CategoryIds, cancellationToken);

			return NoContent();
		}
	}
}
