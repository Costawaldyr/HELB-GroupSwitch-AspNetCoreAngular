using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.Categories
{
	public class SetStudentCategoriesRequest
	{
		[Required]
		public List<int> CategoryIds { get; set; } = new();
	}
}
