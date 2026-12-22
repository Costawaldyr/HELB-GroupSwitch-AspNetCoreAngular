using GroupSwitch.Data.Entities;
using System.ComponentModel.DataAnnotations;

namespace GroupSwitch.Api.Dto.Categories
{
	public class CreateVirtualCategoryRequest
	{
		[Required(AllowEmptyStrings = false)]
		[MaxLength(VirtualCategory.CodeMaxLength)]
		public string Code { get; set; } = string.Empty;

		[Required(AllowEmptyStrings = false)]
		[MaxLength(VirtualCategory.NameMaxLength)]
		public string Name { get; set; } = string.Empty;
	}
}
