using GroupSwitch.Data.Entities;
using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.Categories
{
	public class UpdateVirtualCategoryRequest
	{
		[Required(AllowEmptyStrings = false)]
		[MaxLength(VirtualCategory.NameMaxLength)]
		public string Name { get; set; } = string.Empty;
	}
}
