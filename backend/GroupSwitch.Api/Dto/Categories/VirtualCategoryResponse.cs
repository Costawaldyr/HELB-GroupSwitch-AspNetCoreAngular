using GroupSwitch.Data.Entities;

namespace GroupSwitch.Api.Dto.Categories
{
	public record VirtualCategoryResponse(int Id, string Code, string Name)
	{
		public static VirtualCategoryResponse FromEntity(VirtualCategory category)
		{
			return new VirtualCategoryResponse(category.Id, category.Code, category.Name);
		}
	}
}
